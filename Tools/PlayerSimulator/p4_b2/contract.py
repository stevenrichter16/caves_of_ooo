"""Same public frame size and reviewed v4 wire format for both roles."""

from campaign2.contract import VIEW
from p4_stage_b_v2.contract import (
    PROMPT,
    VERSION,
    Rejected,
    Update,
    decode,
    diagnostic,
    update,
    wire,
)

__all__ = [
    "PROMPT",
    "VERSION",
    "VIEW",
    "Rejected",
    "Update",
    "decode",
    "diagnostic",
    "update",
    "wire",
]
