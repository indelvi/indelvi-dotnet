# Contribute a change

## Choose where to start

| You want to | Do this |
| --- | --- |
| Report a security problem | Follow the [security policy](SECURITY.md). Do not open an issue. |
| Report a bug or ask a question | [Open an issue](https://github.com/indelvi/indelvi-dotnet/issues/new). For a bug, give the package, its version, code that shows the problem, what you expected and what happened. |
| Fix a bug or correct the documentation | Open a pull request. You need no issue. |
| Add a feature or change a public API | Describe it in an issue first, and wait until a maintainer agrees. It may already be planned, or may not fit. |

Never include real personal data in an issue, a test or an example.

## Make the change

1. If you cannot push to this repository, fork it. Start a new branch from the latest `main`.
2. [Build and test](README.md#build-and-test) the solution before you change anything. If it fails, you then know that
   your change is not the cause.
3. Make the change, and follow the [rules](README.md#rules). A bug fix needs a test that fails without it.
4. If you change a public API, [record it](README.md#public-api-lists).
5. Build and test again, run `dotnet format Indelvi.slnx`, then [check spelling and lint](README.md#spelling-and-lint).

Do not change the version. A release pull request does that, as the [versioning policy](docs/versioning.md) describes.

## Open a pull request

1. Open a draft pull request against `main`. Its title follows
   [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/), with the family as the scope, such as
   `fix(speech): correct a symbol`. Add `!` before the colon for a
   [breaking change](docs/versioning.md#version-numbers), and explain it in the description.
2. Say in the description what you changed and why. If AI wrote any of the change or its description, say so there.
3. Fix each check that fails. If your pull request comes from a fork, a maintainer may have to approve the run first.
4. When the checks pass, mark the pull request as ready for review. A maintainer merges it with a squash.

## License of your contribution

Your contribution is licensed under the [MIT license](LICENSE) of this repository, as
[GitHub's terms](https://docs.github.com/en/site-policy/github-terms/github-terms-of-service#6-contributions-under-repository-license)
say. You must have the right to license it that way. There is no other agreement to sign.

If you add code or data that someone else wrote, give its source and its license in the pull request.
