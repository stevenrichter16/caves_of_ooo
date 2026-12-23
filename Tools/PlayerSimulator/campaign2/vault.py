"""Same simulator service. Only translate native access failures for recovery."""

from player_sim.storage import canonical, require
from subscription.keychain import Keychain
from subscription.network import Halt
from subscription.stream import decode


class AppVault(Keychain):
    def status(self, status, default):
        if status == self.k.errSecSuccess:
            return
        if status in (-25308, -25315):
            raise Halt("keychain-locked")
        if status in (-128, -25293, -25243):
            raise Halt("keychain-denied")
        if status == -25299:
            raise Halt("duplicate-registration")
        raise Halt(default)

    def get(self, label):
        k = self.k
        query = self._query(label)
        query.update({k.kSecMatchLimit: k.kSecMatchLimitOne, k.kSecReturnData: True})
        rc, data = k.SecItemCopyMatching(query, None)
        if rc == k.errSecItemNotFound:
            return None
        self.status(rc, "keychain-read")
        return decode(bytes(data))

    def put(self, label, item, *, create=False):
        k = self.k
        query = self._query(label)
        value = {k.kSecValueData: canonical(item)}
        if create:
            rc, _ = k.SecItemAdd({**query, **value}, None)
        else:
            rc = k.SecItemUpdate(query, value)
        self.status(rc, "keychain-write")
        require(self.get(label) == item, "keychain verification failed")
