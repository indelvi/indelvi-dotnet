# Agent instructions

<!-- BEGIN axiotypic/standards agents:shared v0.3.0 -->
## Shared conventions

Edit this synced block at its [source](https://github.com/axiotypic/standards/tree/main/standards/shared).
`check-agent-standards` rejects local edits. More specific repository instructions take precedence.

- **GitHub writing.** Before writing a commit message, issue, PR or comment, read
  [docs/agents/conventions.md](docs/agents/conventions.md). Before triaging, read
  [docs/agents/triage-labels.md](docs/agents/triage-labels.md).
- **AI sessions.** Keep authorship credit. Before committing or posting on GitHub, remove AI
  session links, IDs and session trailers. Check reviews, replies and quoted text too.
- **Parallel work.** In a linked Git worktree or alongside other agents, use your own browser
  session and stop only processes you started. Change shared tools only when asked. Keep secrets
  and local settings in their original checkout.
- **Workflow pins.** Pin external `uses:` references to a full commit ID, of 40 or 64 characters,
  with the release in a comment, for example `owner/repo@<commit ID> # v1.2.3`.
  `check-agent-standards` reads the release of these standards from that comment.
- **Commit IDs.** They have 40 characters in some repositories and 64 in others. A script, check or
  record that reads one accepts both. Git cannot fetch or merge between the two formats, so compare
  files by their content.
- **pnpm.** Install pnpm itself, at the version `packageManager` names, and run `pnpm`. Do not use
  Corepack, which Node 26 does not include.
- **Code owners.** Name a person or a team that exists in `CODEOWNERS`. GitHub asks nobody to review
  for a name it does not know.
<!-- END axiotypic/standards agents:shared -->

This repository is public. Never add a private package, workflow, URL, issue link or internal
identifier, and never commit a secret.

- **Build and test:** `dotnet build Indelvi.slnx` and `dotnet test --solution Indelvi.slnx`, with the SDK
  that `global.json` names.
- **Families:** follow the [layout](README.md#layout-of-a-family). Name test projects `*.Tests`.
- **Packages:** put versions in `Directory.Packages.props`, never in a project.
- **Versions:** every package has the version in `eng/Version.props`. Never set a version in a family or
  project, and change it only in a release pull request, as the [versioning policy](docs/versioning.md) describes.
- **Warnings are errors.** Fix the code rather than suppress a rule. Where a suppression is right, keep it
  narrow and say why.
- **Formatting and style:** run `dotnet format Indelvi.slnx` before committing; CI fails if it would change
  anything. Style rules are warnings, so a violation fails the build.
  Start each C# file with the license header that `.editorconfig` sets.
- **Spelling and lint:** use US English in names, comments and documentation. Run `pnpm install` once, then
  `pnpm lint` before committing. Fix the text rather than add a word. Add a name or domain term to
  `spelling.dic`, and a keyword or tool name to `cspell.yaml`.
- **Workflows:** pin each action to a full commit SHA, with its release in a comment:
  `owner/repo@<sha> # v1.2.3`. Give a workflow read-only permissions unless a job needs more. Run fork
  builds on GitHub-hosted runners, never on Indelvi's own.
- **Commits and pull requests:** use Conventional Commits, `type(scope): description`, with the family as
  the scope. Open pull requests as drafts.
- **AI authorship:** disclose it in pull requests and issues, never in files. Remove any `Claude-Session` trailer.
