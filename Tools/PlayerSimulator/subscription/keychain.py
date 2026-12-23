"""One native Keychain record per account, with in-place replacement on rotation."""

import sys

from player_sim.storage import canonical, require

from .network import Halt
from .stream import decode

SERVICE = "com.cavesofooo.playersimulator.chatgpt-plan.v1"


class Keychain:
    def __init__(self):
        if sys.platform != "darwin":
            raise Halt("mac-required")
        import Security

        self.k = Security

    def _query(self, label):
        k = self.k
        return {
            k.kSecClass: k.kSecClassGenericPassword,
            k.kSecAttrService: SERVICE,
            k.kSecAttrAccount: label,
            k.kSecAttrSynchronizable: False,
        }

    def get(self, label):
        k = self.k
        query = self._query(label)
        query.update({k.kSecMatchLimit: k.kSecMatchLimitOne, k.kSecReturnData: True})
        status, data = k.SecItemCopyMatching(query, None)
        if status == k.errSecItemNotFound:
            return None
        if status != k.errSecSuccess:
            raise Halt("keychain-read")
        return decode(bytes(data))

    def put(self, label, item, *, create=False):
        k = self.k
        query = self._query(label)
        value = {k.kSecValueData: canonical(item)}
        if create:
            status, _ = k.SecItemAdd({**query, **value}, None)
        else:
            status = k.SecItemUpdate(query, value)
        if status != k.errSecSuccess:
            raise Halt("keychain-write")
        require(self.get(label) == item, "keychain verification failed")
