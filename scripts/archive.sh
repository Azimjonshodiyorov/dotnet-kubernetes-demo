#!/bin/sh
set -eu
dst="/archive/wal/$2"
if test -f "$dst"; then cmp -s "$1" "$dst"; exit; fi
cp "$1" "$dst.tmp"
sync "$dst.tmp"
mv "$dst.tmp" "$dst"
sync -f /archive/wal
