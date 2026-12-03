import { watch, readFileSync, realpathSync, readdirSync, statSync } from 'node:fs';
import { dirname, isAbsolute, join, relative, sep } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

// The v0.8.1 worker updates its analysis inputs at its 400 ms debounce.
const analysisDelay = 400;
const sourcePattern = /\.(st|il)$/i;

function filePath(uri) {
  try {
    return fileURLToPath(uri);
  } catch {
    return null;
  }
}

function workspaceRoot(params) {
  const folders = params.workspaceFolders;
  if (folders?.length > 1) return null;
  const uri = folders?.[0]?.uri ?? params.rootUri;
  const path = uri ? filePath(uri) : params.rootPath;
  if (!path || !isAbsolute(path)) return null;

  // A standalone editor also supplies its parent as workspace. Only a
  // native PLC project is eligible for recursive discovery.
  const entries = readdirSync(path, { withFileTypes: true });
  if (entries.filter(entry => entry.isFile() && /\.plcproj$/i.test(entry.name)).length !== 1 ||
      !entries.some(entry => entry.isDirectory() && entry.name === 'ProjectFiles')) return null;
  return realpathSync(join(path, 'ProjectFiles'));
}

export function createWorkspaceSync(discoverSTFiles, sendToWorker, sendToClient) {
  const documents = new Map();
  const aliases = new Map();
  const refresh = new Set();
  const awaitingAnalysis = new Set();
  let sourceRoot;
  let sourceWatcher;
  let rootWatcher;
  let scanTimer;
  let rearmWatcher = false;
  let refreshTimer;
  let contextChanged = false;
  let refreshDue = false;
  let stopped = false;

  function notify(method, params) {
    sendToWorker({ jsonrpc: '2.0', method, params });
  }

  function identify(uri) {
    if (aliases.has(uri)) return aliases.get(uri);
    const path = filePath(uri);
    if (!path) return uri;
    try {
      return pathToFileURL(realpathSync(path)).href;
    } catch {
      return pathToFileURL(path).href;
    }
  }

  function scheduleRefresh() {
    clearTimeout(refreshTimer);
    refreshDue = false;
    refreshTimer = setTimeout(() => {
      refreshDue = true;
      // Publications are versionless in 0.8.1. The quiet window lets
      // earlier open/close publications drain as the latest edits settle.
      if (awaitingAnalysis.size) {
        refreshTimer = setTimeout(() => {
          console.warn('RetroPLC: timed out waiting for workspace analysis.');
          awaitingAnalysis.clear();
          flushRefresh();
        }, 3000);
      } else {
        flushRefresh();
      }
    }, analysisDelay + 50);
  }

  function isNestedProject(directory, cache) {
    if (cache.has(directory)) return cache.get(directory);
    const nested = isNestedProject(dirname(directory), cache) ||
      readdirSync(directory, { withFileTypes: true })
        .some(entry => entry.isFile() && /\.plcproj$/i.test(entry.name));
    cache.set(directory, nested);
    return nested;
  }

  function flushRefresh() {
    if (stopped || !refreshDue || awaitingAnalysis.size) return;
    clearTimeout(refreshTimer);
    refreshDue = false;
    for (const [uri, document] of documents) {
      if (document.editor && (contextChanged || refresh.has(uri)))
        change(uri, document, document.text, false);
    }
    contextChanged = false;
    refresh.clear();
  }

  function open(uri, text, languageId, editor = null) {
    const editors = new Map(editor ? [[editor, text]] : []);
    const document = { text, version: 1, editor, editors, fingerprint: null, inode: null, diagnostics: null };
    documents.set(uri, document);
    notify('textDocument/didOpen', { textDocument: { uri, text, languageId, version: 1 } });
    return document;
  }

  function updateEditor(uri, document, editor, text) {
    document.editors.delete(editor);
    document.editors.set(editor, text);
    document.editor = editor;
    if (text !== document.text) change(uri, document, text);
  }

  function change(uri, document, text, affectsContext = true) {
    document.text = text;
    if (affectsContext) {
      awaitingAnalysis.add(uri);
      contextChanged = true;
      scheduleRefresh();
    }
    notify('textDocument/didChange', {
      textDocument: { uri, version: ++document.version },
      contentChanges: [{ text }]
    });
  }

  function close(uri) {
    documents.delete(uri);
    awaitingAnalysis.delete(uri);
    refresh.delete(uri);
    notify('textDocument/didClose', { textDocument: { uri } });
    contextChanged = true;
    scheduleRefresh();
  }

  function scan() {
    if (stopped) return;
    const paths = new Set();
    const nestedProjects = new Map([[sourceRoot, false]]);
    const names = new Set();
    const duplicates = new Set();
    let files;
    try {
      files = realpathSync(sourceRoot) === sourceRoot ? discoverSTFiles(sourceRoot) : [];
    } catch (error) {
      if (error.code !== 'ENOENT') {
        console.warn('RetroPLC: could not discover workspace sources:', error.message);
        return;
      }
      files = [];
    }
    for (const path of files) {
      const rel = relative(sourceRoot, path);
      if (isAbsolute(rel) || rel === '..' || rel.startsWith('..' + sep) ||
          rel.split(sep)[0].toLowerCase() === 'tests' || !sourcePattern.test(path)) continue;

      const uri = pathToFileURL(path).href;
      try {
        if (isNestedProject(dirname(path), nestedProjects)) continue;
      } catch (error) {
        if (error.code !== 'ENOENT') {
          paths.add(uri);
          console.warn('RetroPLC: could not check source ownership:', error.message);
        }
        continue;
      }
      paths.add(uri);
      const name = rel.split(sep).at(-1);
      if (names.has(name)) duplicates.add(name);
      names.add(name);

      let document = documents.get(uri);
      try {
        const { mtimeNs, ctimeNs, size, ino } = statSync(path, { bigint: true });
        const fingerprint = `${mtimeNs}:${ctimeNs}:${size}:${ino}`;
        if (document?.fingerprint === fingerprint) continue;
        if (document?.inode != null && document.inode !== ino) rearmWatcher = true;
        const text = document?.editor ? document.text : readFileSync(path, 'utf8');
        if (!document) {
          document = open(uri, text, path.toLowerCase().endsWith('.il') ? '.il' : '.st');
          contextChanged = true;
        } else if (!document.editor && text !== document.text) {
          change(uri, document, text);
        }
        document.fingerprint = fingerprint;
        document.inode = ino;
      } catch (error) {
        if (error.code !== 'ENOENT')
          console.warn(`RetroPLC: could not synchronize '${path}':`, error.message);
      }
    }
    for (const [uri, document] of documents) {
      if (!paths.has(uri)) {
        document.fingerprint = null;
        if (!document.editor) close(uri);
      }
    }
    if (duplicates.size)
      console.warn('RetroPLC: duplicate source basenames also conflict in the PLC build:', [...duplicates].join(', '));
    if (rearmWatcher) {
      rearmWatcher = false;
      watchSources();
    }
    if (contextChanged) scheduleRefresh();
  }

  function scheduleScan(rearm = false) {
    if (stopped) return;
    rearmWatcher ||= rearm;
    clearTimeout(scanTimer);
    // On Linux a replacement may arrive as "change" rather than "rename".
    // scan checks inodes and reattaches the watcher once per replacement burst.
    scanTimer = setTimeout(scan, 100);
  }

  function watchSources() {
    sourceWatcher?.close();
    sourceWatcher = undefined;
    try {
      if (realpathSync(sourceRoot) !== sourceRoot) return;
      const watcher = watch(sourceRoot, { recursive: true }, event => {
        if (sourceWatcher === watcher) scheduleScan(event === 'rename');
      });
      sourceWatcher = watcher;
      watcher.on('error', error => {
        watcher.close();
        if (sourceWatcher === watcher) sourceWatcher = undefined;
        console.warn('RetroPLC: source watcher stopped:', error.message);
        scheduleScan();
      });
    } catch (error) {
      if (error.code !== 'ENOENT')
        console.warn('RetroPLC: workspace watching unavailable:', error.message);
    }
  }

  function initialize(params) {
    try {
      sourceRoot = workspaceRoot(params);
      if (!sourceRoot) {
        console.warn('RetroPLC: no unambiguous PLC source workspace; using open documents.');
        return;
      }
      startWatching();
    } catch (error) {
      console.warn('RetroPLC: workspace setup:', error.message);
    }
    if (sourceRoot) scan();
  }

  function startWatching() {
    watchSources();
    try {
      const watcher = watch(dirname(sourceRoot), (_, path) => {
        if (rootWatcher === watcher && (!path || path === 'ProjectFiles')) {
          scheduleScan(true);
        }
      });
      rootWatcher = watcher;
      watcher.on('error', error => {
        watcher.close();
        if (rootWatcher === watcher) rootWatcher = undefined;
        console.warn('RetroPLC: project watcher stopped:', error.message);
      });
    } catch (error) {
      console.warn('RetroPLC: project watching unavailable:', error.message);
    }
  }

  function clearWorkspace() {
    clearTimeout(scanTimer);
    clearTimeout(refreshTimer);
    sourceWatcher?.close();
    rootWatcher?.close();
    sourceWatcher = rootWatcher = undefined;
    documents.clear();
    aliases.clear();
    refresh.clear();
    awaitingAnalysis.clear();
    contextChanged = refreshDue = false;
    rearmWatcher = false;
  }

  function dispose() {
    stopped = true;
    clearWorkspace();
  }

  let initializeParams;
  function receive(message) {
    const { method, params } = message;
    if (method === 'initialize') initializeParams = params;
    if (method === 'initialized') {
      sendToWorker(message);
      initialize(initializeParams ?? {});
      return;
    }
    if (method === 'shutdown' || method === 'exit') dispose();
    if (!sourceRoot || stopped) {
      sendToWorker(message);
      return;
    }
    if (method === 'workspace/didChangeWatchedFiles') scheduleScan();
    const input = params?.textDocument;
    if (!input || !filePath(input.uri)) {
      sendToWorker(message);
      return;
    }

    if (method === 'textDocument/didOpen' && !rootWatcher && !sourceWatcher) {
      startWatching();
      scan();
    }
    const uri = identify(input.uri);
    const document = documents.get(uri);
    switch (method) {
      case 'textDocument/didOpen':
        aliases.set(input.uri, uri);
        if (!document) {
          open(uri, input.text, input.languageId, input.uri);
          contextChanged = true;
        } else {
          updateEditor(uri, document, input.uri, input.text);
        }
        refresh.add(uri);
        scheduleRefresh();
        return;
      case 'textDocument/didChange':
        if (document?.editors.has(input.uri) && params.contentChanges.at(-1)?.range === undefined) {
          const text = params.contentChanges.at(-1)?.text;
          if (typeof text === 'string') updateEditor(uri, document, input.uri, text);
        }
        return;
      case 'textDocument/didClose':
        aliases.delete(input.uri);
        if (!document?.editors.delete(input.uri) || document.editor !== input.uri) return;
        const remaining = [...document.editors].at(-1);
        if (remaining) {
          updateEditor(uri, document, ...remaining);
          refresh.add(uri);
          scheduleRefresh();
          return;
        }
        document.editor = null;
        document.diagnostics = null;
        sendToClient({ jsonrpc: '2.0', method: 'textDocument/publishDiagnostics',
          params: { uri: input.uri, diagnostics: [] } });
        if (![...documents.values()].some(entry => entry.editor)) {
          // Studio may cache the server after closing the project. Give
          // up disk registrations and watchers until another editor opens.
          for (const uri of documents.keys())
            notify('textDocument/didClose', { textDocument: { uri } });
          clearWorkspace();
          return;
        }
        if (document.fingerprint !== null) {
          try {
            const saved = readFileSync(fileURLToPath(uri), 'utf8');
            if (saved !== document.text) change(uri, document, saved);
          } catch {
            close(uri);
          }
        } else {
          close(uri);
        }
        scheduleScan();
        return;
      case 'textDocument/didSave':
        if (document?.editors.has(input.uri) && typeof params.text === 'string')
          updateEditor(uri, document, input.uri, params.text);
        scheduleScan();
        break;
    }
    sendToWorker({ ...message, params: { ...params, textDocument: { ...input, uri } } });
  }

  function publish(message) {
    if (sourceRoot && message.method === 'textDocument/publishDiagnostics') {
      const { uri } = message.params;
      const document = documents.get(uri);
      awaitingAnalysis.delete(uri);
      if (refreshDue && !awaitingAnalysis.size) queueMicrotask(flushRefresh);
      // The worker has no separate index-only lifecycle. Keep its disk
      // publications private and let OneWare own diagnostics for editors.
      if (!document?.editor || refresh.has(uri)) return;
      const diagnostics = JSON.stringify([document.editor, message.params.diagnostics]);
      if (diagnostics === document.diagnostics) return;
      document.diagnostics = diagnostics;
      message = { ...message, params: { ...message.params, uri: document.editor } };
    }
    sendToClient(message);
  }

  return { receive, publish, dispose };
}
