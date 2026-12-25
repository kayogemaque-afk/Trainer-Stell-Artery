#!/bin/sh
# Gera ponte.dll (64 bits, como o jogo). Precisa do gcc-mingw-w64-x86-64.
set -e
cd "$(dirname "$0")"
x86_64-w64-mingw32-gcc -shared -O2 -s -Wall -Wextra -Wl,--no-insert-timestamp -o ponte.dll ponte.c -luser32
