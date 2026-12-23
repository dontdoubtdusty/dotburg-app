# Changelog format

Every project keeps a `CHANGELOG.md` for the people who use it: what changed in each version, in their words. Dusty's
Imaginarium shows it on each project's page. The session log stays the developer record; the changelog is the player one.

## Where
- `CHANGELOG.md` next to the project's `README.md`. One per product: a repo with two products keeps one beside each
  (srd-helper: the userscript's at the repo root, Kettle's in `kettle/`).
- The seven Big apps each keep their own.

## When
- In the same change that bumps the version (`versioning.md`): no version bump without its changelog entry, and no
  entry without a bump.
- Several bumps in one session each get their own entry.

## Format
```
# Changelog

## 0.95.0 (2026-12-04)
- Click any dot-man or building to see who they are and their life story.

## 0.94.4 (2026-12-04)
- Dot-men are easier to pick out on the map.
```
- Newest first. Heading is exactly `## <version> (<YYYY-MM-DD>)`, so tools can read it.
- One to three bullets per version, one line each.
- Player wording: what they will see or can now do. No build, test, soak, refactor, warning-count or file-name talk.
- A version with nothing a user would notice gets one bullet: `- Behind-the-scenes fixes.`
- No emojis, no marketing words.

## Back-filling an existing project
Write the history from the project's session log (and archive), one entry per version it names, newest first. Where
the log does not say which version a change was, fold it into the nearest named version. History older than the log:
one last entry, `## Earlier versions`, with a one-line summary. Show the owner the file before moving on.

## Copies
The master copy is `GitHub/claude/changelog-format.md`. Whole-file copies live in each project's `claude/` folder, the
same way as `versioning.md` and `readme-format.md`: change the master first, then copy it over every copy.
