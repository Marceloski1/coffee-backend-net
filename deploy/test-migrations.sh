#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
# Unique project and tmpfs MySQL prevent access to any existing Coffee volume.
test_project="coffee-migrations-test-$$"
cleanup() {
    docker compose -p "$test_project" -f compose.migration-tests.yml down --remove-orphans
}
trap cleanup EXIT
docker compose -p "$test_project" -f compose.migration-tests.yml up \
    --build --abort-on-container-exit --exit-code-from tests
