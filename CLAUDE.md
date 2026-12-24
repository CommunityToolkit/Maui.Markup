@AGENTS.md

Claude Code reads the shared agent instructions from AGENTS.md; add Claude-only notes below this line.

## Keep the guidance in sync with CommunityToolkit.Maui

* The guidance files (this file, `AGENTS.md`, `CONTRIBUTING.md`, `.editorconfig`, `.github/copilot-instructions.md`, `.github/instructions/*`, `.github/prompts/*`, the PR template and the issue forms) and the Claude rules for this repo must always stay in sync with [CommunityToolkit.Maui's](https://github.com/CommunityToolkit/Maui) (CTM). CTM is the source and is usually ahead.
* Before you change any of them, compare with CTM's `main` and pull in what changed there. Do this for each maintainer's local Claude memory and rules for this repo too.
* A Claude rule added here must also be added to CTM, unless it is specific to Markup's C# extension methods. Only Markup-specific rules stay here.

## Logic in every binding

* Every binding method, `BindCommand` included, accepts logic in each getter and setter it has. Require it in every plan, implementation and review of a binding method, and repeat it in the prompt of every agent that writes or reviews one. The rule, its exceptions and what applies until #560 ships: [CONTRIBUTING.md](CONTRIBUTING.md#logic-in-every-binding).
