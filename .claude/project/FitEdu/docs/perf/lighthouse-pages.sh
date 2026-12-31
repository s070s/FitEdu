#!/usr/bin/env bash
# Lighthouse (cached 13.5.0, no download) on FitEdu's public pages, mobile and desktop.
set -u
OUT=/tmp/claude/fe-lh
mkdir -p "$OUT" /tmp/claude/browser-profiles
export TEMP="$(cygpath -w /tmp/claude/browser-profiles)" TMP="$(cygpath -w /tmp/claude/browser-profiles)"
for page in home:/ courses:/courses blog:/blog paths:/paths exercises:/exercises pricing:/pricing; do
  name="${page%%:*}"; path="${page#*:}"
  for form in mobile desktop; do
    extra=""; [ "$form" = desktop ] && extra="--preset=desktop"
    npx -y lighthouse@13.5.0 "http://localhost:5090$path" --quiet --chrome-flags="--headless=new" $extra \
      --output json --output-path "$(cygpath -m "$OUT/$name-$form.json")" \
      --only-categories=performance,accessibility,best-practices,seo >/dev/null 2>&1
    echo "$name $form exit $?"
  done
done
