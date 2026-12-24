"""Enroll the new roster with independent controls, notification gates and immutable roots."""

from phase4.live import store as prior_store

from . import carry, frozen, plan

_entry = frozen("registration")
_entry.proposal = plan
_spec = _entry.specification


def specification():
    return dict(
        _spec(),
        schema=2,
        isolation={"release": carry.RELEASE, "heads": carry.HEADS, "launcher": carry.FINGERPRINT},
    )


_entry.specification = specification
completed, verify, allow = _entry.completed, _entry.verify, _entry.allow


def enroll():
    # Detect drift before creating any new root, watermark or clock.
    with prior_store.open_study(readonly=True) as (prior, _, _):
        carry.host(prior)
    return _entry.enroll()
