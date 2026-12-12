#!/usr/bin/env bash
set -euo pipefail

fail() { printf '%s\n' "$1" >&2; exit 2; }
usage='Usage: bash scripts/deploy.sh development|staging|production [--render]'
target=${1:-}
mode=${2:-}
[[ $# -le 2 && ( -z "$mode" || "$mode" == --render ) ]] || fail "$usage"
case "$target" in
  development|staging|production) ;;
  *) fail "$usage" ;;
esac

registry=${REGISTRY_PREFIX:-}
tag=${IMAGE_TAG:-}
if [[ "$target" != development || -n "$registry" || -n "$tag" ]]; then
  [[ "$registry" =~ ^[a-z0-9][a-z0-9.-]*(:[0-9]{1,5})?(/[a-z0-9][a-z0-9._-]*)+$ ]] ||
    fail 'Set REGISTRY_PREFIX to registry.example.org/team/repo (without a scheme or trailing slash).'
  [[ "$tag" =~ ^[a-zA-Z0-9_][a-zA-Z0-9_.-]{0,127}$ && "$tag" != latest ]] ||
    fail 'Set IMAGE_TAG to a published, immutable tag.'
fi
if [[ "$target" == production ]]; then
  [[ "$tag" =~ ^[0-9a-f]{40}$ ]] || fail 'Production requires the full published commit SHA.'
  host=${INGRESS_HOST:-}
  label='[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?'
  [[ ${#host} -le 253 && "$host" =~ ^$label([.]$label)+$ && "$host" != demo.example.com ]] ||
    fail 'Set INGRESS_HOST to the real DNS name covered by demo-tls.'
fi
if [[ "$mode" != --render ]]; then
  : "${KUBE_CONTEXT:?Set KUBE_CONTEXT explicitly or use --render}"
fi

# One temporary overlay per invocation. Never edit a checked-out overlay or write Secret data.
root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
work=$(mktemp -d "$root/k8s/.render.XXXXXXXX")
trap 'rm -f -- "$work/kustomization.yaml" "$work/resources.yaml"; rmdir -- "$work"' EXIT
{
  printf 'apiVersion: kustomize.config.k8s.io/v1beta1\nkind: Kustomization\n'
  printf 'resources: ["../overlays/%s"]\n' "$target"
  if [[ -n "$registry" ]]; then
    printf 'images:\n'
    for component in demo-api demo-worker demo-frontend; do
      printf '  - name: %s\n    newName: "%s/%s"\n    newTag: "%s"\n' "$component" "$registry" "$component" "$tag"
    done
  fi
  if [[ "$target" == production ]]; then
    cat <<YAML
patches:
  - target: {kind: Ingress, name: demo}
    patch: |-
      - {op: replace, path: /spec/rules/0/host, value: "$host"}
      - {op: replace, path: /spec/tls/0/hosts/0, value: "$host"}
YAML
  fi
} > "$work/kustomization.yaml"

kubectl kustomize "$work" > "$work/resources.yaml"
if [[ -n "$registry" ]]; then
  for component in demo-api demo-worker demo-frontend; do
    grep -Fq "image: $registry/$component:$tag" "$work/resources.yaml" ||
      fail "Missing image replacement for $component."
  done
fi
if [[ "$mode" == --render ]]; then
  cat "$work/resources.yaml"
  exit 0
fi

cluster=(kubectl --context "$KUBE_CONTEXT" --namespace demo)
"${cluster[@]}" apply --dry-run=server -f "$work/resources.yaml"
"${cluster[@]}" apply -f "$work/resources.yaml"
for app in api worker frontend; do
  "${cluster[@]}" rollout status "deployment/$app" --timeout=180s
done
