#!/usr/bin/env bash
# Put the front page's two videos in the CMS: encode the renders for the web, upload them and publish them as the entry the page
# reads (frontVideos). Only files the host lacks are uploaded, so running it again is cheap.
#
# Usage: scripts/front-videos.sh [folder with the renders, default ../aronia-video/renders] [options for aronia apply]
#   scripts/front-videos.sh                                              # the site running locally
#   scripts/front-videos.sh ../aronia-video/renders -e production        # the live site, once the release with frontVideos is out
#   scripts/front-videos.sh ../aronia-video/renders --dry-run            # show what would change
# Needs ffmpeg with libx264, and `dotnet aronia login` for the environment.
set -euo pipefail
cd "$(dirname "$0")/.."
# Beside the main checkout, also when this runs in a worktree.
renders="$(dirname "$(git rev-parse --path-format=absolute --git-common-dir)")/../aronia-video/renders"
if [[ $# -gt 0 && "$1" != -* ]]; then renders="$1"; shift; fi
files="seed/videos/files"
mkdir -p "$files"

# encode <render> <name> <frames the preview keeps, in seconds>. An encode is made again when its render is newer.
encode() {
  local from="$renders/$1" full="$files/$2.mp4" preview="$files/$2-preview.mp4"
  if [[ ! -f "$from" ]]; then
    [[ -f "$full" && -f "$preview" ]] && return
    echo "No render at $from" >&2; exit 1
  fi
  if [[ ! -f "$full" || "$from" -nt "$full" ]]; then
    echo "Encoding $2" >&2
    ffmpeg -v error -y -i "$from" -c:v libx264 -crf 22 -preset slow -pix_fmt yuv420p -c:a aac -b:a 128k -movflags +faststart "$files/.part.mp4"
    mv "$files/.part.mp4" "$full"
  fi
  if [[ ! -f "$preview" || "$from" -nt "$preview" ]]; then
    ffmpeg -v error -y -i "$from" -an -vf "select='$3',setpts=N/30/TB,fps=30,scale=1280:-2" -c:v libx264 -crf 27 -preset slow -pix_fmt yuv420p -movflags +faststart "$files/.part.mp4"
    mv "$files/.part.mp4" "$preview"
  fi
}
encode editors-chair.mp4 aronia-for-editors 'between(t,6.1,12)+between(t,29.6,35)+between(t,70,79.5)'
encode dev-follow-one-field.mp4 aronia-for-developers 'between(t,0,14.2)+between(t,48.5,55.8)'

dotnet aronia apply seed/videos/plan.yaml "$@"
