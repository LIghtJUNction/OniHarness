"""OniHarness native tests and explicit connections to a running OniMcp server."""

from typing import TYPE_CHECKING

from ._version import __version__
from .harness import CommandError, Harness, HarnessError, TestFailure, TestReport
from .notebook import GameFrame
from .scenario import Cell, Expectation, Region, Scenario, expect
from .suite import DefinitionError, Suite, parametrize

if TYPE_CHECKING:
    from .mcp import Game, McpClient, McpError
else:
    # Scenario-only runs do not need the HTTP client and its dependencies.
    def __getattr__(name: str) -> object:
        if name not in {"mcp", "Game", "McpClient", "McpError"}:
            raise AttributeError(f"module {__name__!r} has no attribute {name!r}")
        from importlib import import_module

        module = import_module(".mcp", __name__)
        value = module if name == "mcp" else getattr(module, name)
        globals()[name] = value
        return value

    def __dir__() -> list[str]:
        return sorted(set(globals()) | set(__all__) | {"mcp"})

__all__ = [
    "Cell",
    "CommandError",
    "DefinitionError",
    "Expectation",
    "Game",
    "GameFrame",
    "Harness",
    "HarnessError",
    "McpClient",
    "McpError",
    "Region",
    "Scenario",
    "Suite",
    "TestFailure",
    "TestReport",
    "__version__",
    "expect",
    "parametrize",
]
