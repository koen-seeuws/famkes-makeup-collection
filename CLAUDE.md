# CLAUDE.md

## Git workflow

Every feature or change I ask for goes through its own branch and pull request — never commit directly to `main`.

- **New feature/change:** start from an up-to-date `main` (`git checkout main && git pull`), create a new branch, commit the work there, push it, and open a PR to `main` with `gh pr create`.
- **Branch naming:** use a prefix that matches the kind of change, followed by a short kebab-case description, e.g. `feature/postgres-persistence`, `fix/duplicate-product-entries`, `chore/flatten-solution-folders`.
- **Follow-up changes to the same feature:** if I ask for changes to a feature that already has a branch/PR (open, not yet merged), check out that existing branch, commit there and push, so the existing PR gets updated. Do not create a new branch or PR for it.
- **Unsure which branch?** If it's unclear whether a request belongs to an existing feature branch or is a new change, ask before committing.
- Once a feature's PR is merged, any further changes to it are a new change: new branch from `main`, new PR.

## Releasing

A version tag publishes the `:latest` image for production, so only tag or release when I ask for it. Merging a PR is not a release.

- **What to release:** the latest commit on `main`, never a feature branch. Wait until both the *CI* and the *Docker image* workflow have succeeded on that commit. PRs that are still open are not part of the release: tell me which ones, don't merge them unasked.
- **Version:** `vMAJOR.MINOR.PATCH`, counted up from the latest release (`gh release list`). New features raise the minor version (`v1.0.2` → `v1.1.0`), only fixes and small touch-ups raise the patch version (`v1.0.1` → `v1.0.2`). Ask before raising the major version.
- **Tag and release in one go**, with the tag as the title and the notes GitHub generates from the merged PRs:

  ```bash
  git fetch origin --tags
  gh release create v1.2.3 --target "$(git rev-parse origin/main)" --title v1.2.3 --generate-notes
  ```

- **Check the result:** the tag starts the *Docker image* workflow. The release is done once that run has succeeded and has published `:latest`, `:1.2.3` and `:1.2`. Production only gets the new version when its stack is updated in Portainer, see `deploy/README.md`.
- **Never move, reuse or delete a published tag.** If something is wrong with a release, fix it through a PR and release a new patch version.

## Commands and queries

- **Command handlers never call other command handlers.** Each command handler is a single use case; shared logic belongs in the domain (aggregates) or in a shared service, not in another command handler.
- **Query handlers never call other query handlers.** Each query handler fetches its own data.
- **A command handler may call a query handler** when it needs information on top of what the aggregates it loads already provide.

### Where query handlers live

The query and its reply are always in `Application.Abstractions`, under `Queries/<QueryName>`. The handler is in `QueryHandlers/<QueryName>` of the project these rules point to:

- **It reads from one source: the infrastructure project of that source.** `Infrastructure.EFC` for the collection, `Infrastructure.Identity` for users and invites, `Infrastructure.InciApi`, `Infrastructure.OpenBeautyFacts` and `Infrastructure.MakeupApi` for the product catalogs, e.g. `FindProductByBarcode`, `SearchCatalogProducts` and `SearchMakeupApiProducts`. It reads that source directly (`DbContext`, `InciApiClient`), or through a service method that other use cases need too; don't add a service method that only one query handler would use.
- **It combines services or applies rules of its own: `Application.Business`.** It only uses interfaces from `Application.Abstractions`, e.g. `DownloadPicture` (checks the URL and the picture format). A handler that only passes on what one service returns does not belong here.
- **It needs a `DbContext`: always the project of that `DbContext`**, also when it uses a service next to it, e.g. `GetMyPicture` (the database, then the picture storage). `Application.Business` never references an infrastructure project.
