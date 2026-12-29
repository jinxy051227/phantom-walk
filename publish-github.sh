#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
if ! command -v gh >/dev/null; then echo 'Install GitHub CLI: brew install gh'; exit 1; fi
gh auth status || gh auth login --hostname github.com --web --git-protocol https
owner=$(gh api user --jq .login)
repo="$owner/phantom-walk"
if gh repo view "$repo" >/dev/null 2>&1; then echo "$repo already exists. No changes made; review it manually."; exit 1; fi
if [ -e .git ]; then echo 'This folder already has Git history. Review it before publishing.'; exit 1; fi
echo "Creating PRIVATE repository $repo. No participant data should be present."
read -r -p 'Continue? [y/N] ' confirm
[[ "$confirm" == y || "$confirm" == Y ]] || exit 0
git init -b main
git add .
git commit -m 'Initial Phantom Walk research prototype'
gh repo create "$repo" --private --source=. --remote=origin --push
gh repo view "$repo" --web
