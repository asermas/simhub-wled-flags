# Contributing

Thanks for taking the time to contribute!

## Ground rules
- Open an issue before large changes so we can agree on the approach.
- One logical change per pull request.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/):
  `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`.

## Development
```bash
uv sync                # install dependencies
uv run ruff check .    # lint
uv run pytest          # tests
```
All checks must pass before a PR is merged.

## Engineering code
Anything that computes a physical quantity needs:
1. the formula in the docstring,
2. explicit SI units on inputs and outputs,
3. at least one test with a value verified against literature or a reference tool.

## Reporting bugs
Include: what you ran, what you expected, what happened, version, OS.
