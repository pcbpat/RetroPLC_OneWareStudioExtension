#!/bin/sh
set -eu

# OneWare launches this file by absolute path and passes no arguments.
case "${NODE_EXECUTABLE:-}" in
    /*) ;;
    *) printf '%s\n' 'NODE_EXECUTABLE must name an absolute Node.js executable.' >&2; exit 1 ;;
esac
exec "$NODE_EXECUTABLE" "${0%/*}/language-server.mjs"
