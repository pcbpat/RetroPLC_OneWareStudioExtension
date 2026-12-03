import { EventEmitter } from 'node:events';
import { realpath, stat } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { dirname, isAbsolute, join, relative, sep } from 'node:path';
import { pathToFileURL } from 'node:url';
import { createWorkspaceSync } from './workspace-sync.mjs';

const events = new EventEmitter();
// Reserve stdout for LSP messages.
console.debug = console.log = console.info = console.warn = (...args) => console.error(...args);
function sendToClient(message) {
  const body = Buffer.from(JSON.stringify(message), 'utf8');
  process.stdout.write(Buffer.concat([Buffer.from(`Content-Length: ${body.length}\r\n\r\n`), body]));
}
const sendToWorker = message => globalThis.self.onmessage({ data: message });
let workspace;
globalThis.self = {
  addEventListener(type, listener) { events.on(type, listener); },
  removeEventListener(type, listener) { events.off(type, listener); },
  postMessage(message) { workspace.publish(message); }
};
const strucppHome = process.env.STRUCPP_HOME;
if (!strucppHome || !isAbsolute(strucppHome)) {
  throw new Error('STRUCPP_HOME must contain an absolute path');
}

const manifest = join(strucppHome, 'package.json');
let serverPath;
let compilerPath;
try {
  if (!(await stat(manifest)).isFile()) {
    throw new Error(`Expected a file at ${manifest}`);
  }
  const expectedDir = await realpath(join(strucppHome, 'node_modules', 'strucpp'));
  const require = createRequire(manifest);
  const packageDir = dirname(await realpath(require.resolve('strucpp/package.json')));
  serverPath = await realpath(require.resolve('strucpp/dist/browser-server.js'));
  compilerPath = await realpath(require.resolve('strucpp/node'));
  for (const path of [serverPath, compilerPath]) {
    const entry = relative(expectedDir, path);
    if (packageDir !== expectedDir || !entry || entry === '..' ||
        entry.startsWith(`..${sep}`) || isAbsolute(entry)) {
      throw new Error('STruCpp entries must resolve inside the configured node_modules/strucpp package.');
    }
  }
} catch (error) {
  throw new Error(`Invalid STruCpp installation at ${strucppHome}: ${error.message}`);
}
const { discoverSTFiles } = await import(pathToFileURL(compilerPath).href);
workspace = createWorkspaceSync(discoverSTFiles, sendToWorker, sendToClient);
await import(pathToFileURL(serverPath).href);

function exit() {
  workspace.dispose();
  process.stdin.pause();
  // Flush any queued protocol output before stopping the worker.
  process.stdout.write('', () => process.exit(0));
}

let buffer = Buffer.alloc(0);
process.stdin.on('data', chunk => {
  buffer = Buffer.concat([buffer, chunk]);
  while (true) {
    const end = buffer.indexOf('\r\n\r\n');
    if (end === -1) return;
    const match = buffer.subarray(0, end).toString('ascii').match(/^Content-Length:\s*(\d+)\s*$/im);
    if (!match) throw new Error('Invalid LSP header');
    const length = Number(match[1]);
    const start = end + 4;
    if (buffer.length < start + length) return;
    const message = JSON.parse(buffer.subarray(start, start + length).toString('utf8'));
    buffer = buffer.subarray(start + length);
    workspace.receive(message);
    if (message.method === 'exit') {
      exit();
      return;
    }
  }
});
process.stdin.on('end', exit);
