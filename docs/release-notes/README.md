# Release notes

One file per release tag, named after the tag: `v0.1.0.md` for tag `v0.1.0`. Write it from the commit history,
grouped by [Conventional Commits](https://www.conventionalcommits.org/) type: `feat` under Features, `fix` under
Fixes. Write for players, not developers, and do not cite issue numbers.

`release.yml` passes the file to `gh release create --notes-file` when it exists for the pushed tag. Without the
file it falls back to `--generate-notes`, which only works for pull requests.
