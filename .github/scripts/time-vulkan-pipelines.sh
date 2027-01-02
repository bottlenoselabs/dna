#!/usr/bin/env bash
set -uo pipefail

test=artifacts/bin/$RENDERING/debug/$RENDERING
export MESA_SHADER_CACHE_DIR=$(mktemp -d)
echo "# $1" >> pipelines.txt
DNA_PIPELINE_TIMES=$PWD/pipelines.txt timeout 10m "$test" -noColor -method "*ThenItsTimesAreWritten" | tail -n 1
