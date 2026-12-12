#!/bin/zsh
set -eu
cd "${0:A:h}"
export PATH="$HOME/.unity/bin:$PATH"
unity run "$PWD/District" --log-file "$PWD/build.log" --no-tail -- -executeMethod MacBuild.Build
codesign --force --sign - Build/Zlin-Rain.app
codesign --verify --deep --strict Build/Zlin-Rain.app
