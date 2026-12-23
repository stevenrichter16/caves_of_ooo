"""Public client PKCE and one selected ChatGPT connection. No Codex or shell access."""

import base64
import hashlib
import re
import secrets
import time
import uuid
from urllib.parse import parse_qsl, urlencode, urlsplit

from player_sim.storage import canonical, digest, require
from sixway.provider import unique

from . import network
from .network import Halt
from .plan import PLAN

ISSUER = "https://auth.openai.com"
RESOURCE = "https://api.openai.com/v1"
AUTHORIZE = ISSUER + "/api/accounts/authorize"
DYNAMIC = "dynamic_agent_client"
DIRECT = "chatgpt.tokens.use.direct"
SCOPE = "openid profile email offline_access resource.invoke " + DIRECT
CALLBACK = "/auth/callback"


def metadata():
    data = network.request("discovery")
    require(
        data["issuer"] == ISSUER
        and data["authorization_endpoint"] == AUTHORIZE
        and all(
            data[name] == ISSUER + network.ROUTES[key][2]
            for name, key in (
                ("jwks_uri", "keys"),
                ("token_endpoint", "exchange"),
                ("revocation_endpoint", "revoke"),
            )
        )
        and "RS256" in data["id_token_signing_alg_values_supported"]
        and "S256" in data["code_challenge_methods_supported"],
        "unrecognized issuer",
    )


def identity(encoded, client, nonce, *, refresh=False):
    """Allow only the verified issuer's current RS256 signing keys."""
    import jwt

    check = "header"
    try:
        header = jwt.get_unverified_header(encoded)
        require(
            header["alg"] == "RS256"
            and isinstance(header["kid"], str)
            and header["kid"]
            and not header.get("crit"),
            "unsupported signing key",
        )
        check = "key"
        (key,) = [
            k
            for k in network.request("keys")["keys"]
            if k.get("kid") == header["kid"]
            and k["kty"] == "RSA"
            and k.get("use", "sig") == "sig"
            and k.get("alg", "RS256") == "RS256"
        ]
        check = "claims"
        result = jwt.decode(
            encoded,
            jwt.PyJWK.from_dict(key, algorithm="RS256").key,
            algorithms=["RS256"],
            issuer=ISSUER,
            audience=client,
            options={"require": ["exp", "iat", "iss", "aud", "sub"]},
        )
        check = "audience"
        # OpenID Core allows either a string or an array. Trust just this issued client.
        require(result["aud"] in (client, [client]), "unexpected additional audience")
        check = "subject"
        require(
            type(result["sub"]) is str and result["sub"] and result.get("azp", client) == client,
            "missing identity",
        )
        if not refresh or "nonce" in result:
            check = "nonce"
            require(secrets.compare_digest(result["nonce"], nonce), "nonce mismatch")
        return result["sub"]
    except jwt.PyJWTError as err:
        raise Halt("identity-" + type(err).__name__) from None
    except Exception:
        raise Halt("identity-" + check) from None


def params(query):
    return unique(
        parse_qsl(
            query, keep_blank_values=True, errors="strict", strict_parsing=True, max_num_fields=16
        )
    )


def issued(client):
    return (
        type(client) is str and re.fullmatch(r"[a-zA-Z0-9_-]{6,250}", client) and client != DYNAMIC
    )


class Attempt:
    def __init__(self, host, port, client=None, *, consent=False):
        require(0 < port <= 65535 and (client is None or issued(client)), "bad registration")
        self.state, self.nonce, self.verifier = (secrets.token_urlsafe(48) for _ in range(3))
        self.client = client
        self.redirect = f"http://127.0.0.1:{port}{CALLBACK}"
        self.until = time.monotonic() + 600
        self.used = False
        challenge = hashlib.sha256(self.verifier.encode("ascii")).digest()
        args = dict(
            client_id=client or DYNAMIC,
            ext_agent_host_id=host,
            response_type="code",
            redirect_uri=self.redirect,
            scope=SCOPE,
            resource=RESOURCE,
            state=self.state,
            nonce=self.nonce,
            code_challenge_method="S256",
            code_challenge=base64.urlsafe_b64encode(challenge).decode().rstrip("="),
        )
        if not client:
            args["agent_name_hint"] = PLAN["app"]
        elif consent:
            args["prompt"] = "consent"
        self.url = AUTHORIZE + "?" + urlencode(args)

    def consume(self, path):
        url = urlsplit(path)
        require(
            not self.used
            and time.monotonic() < self.until
            and path.startswith(CALLBACK + "?")
            and url.path == CALLBACK
            and not url.fragment
            and not url.netloc
            and not url.scheme,
            "unexpected callback",
        )
        try:
            args = params(url.query)
        except Exception:
            raise Halt("callback-parameters") from None
        if not secrets.compare_digest(args.get("state", ""), self.state):
            raise Halt("callback-state")
        self.used = True
        if "error" in args:
            raise Halt("declined" if args["error"] == "access_denied" else "authorization")
        client = args.get("client_id", self.client)
        if not client:
            raise Halt("missing-issued-registration")
        if not issued(client):
            raise Halt("registration-format")
        if self.client and client != self.client:
            raise Halt("changed-registration")
        if not args.get("code"):
            raise Halt("missing-code")
        if args.get("iss", ISSUER) != ISSUER:
            raise Halt("callback-issuer")
        return dict(
            client_id=client,
            grant_type="authorization_code",
            code=args["code"],
            code_verifier=self.verifier,
            redirect_uri=self.redirect,
            resource=RESOURCE,
        )


def host_id(vault):
    profile = vault.get("host")
    if profile is None:
        profile = {"id": uuid.uuid4().urn}
        vault.put("host", profile, create=True)
    require(uuid.UUID(profile["id"]).urn == profile["id"], "invalid host identity")
    return profile["id"]


def allowed(scopes):
    return DIRECT in scopes and "resource.invoke" in scopes


class Session:
    """Callers hold the account lock through discovery, refresh and dispatch."""

    def __init__(self, vault, label):
        require(re.fullmatch(r"account-[1-9][0-9]?", label), "invalid account label")
        self.vault = vault
        self.label = label
        self.host = host_id(vault)
        self._data = vault.get(label) or {}
        require(
            not self._data or (self._data["host"] == self.host and issued(self._data["client"])),
            "wrong registration",
        )
        self.generation = 0

    @property
    def connected(self):
        return bool(self._data.get("access"))

    @property
    def expiry(self):
        return self._data.get("expires", 0)

    @property
    def enabled(self):
        return self.connected and allowed(self._data["scopes"])

    @property
    def binding(self):
        require(self._data.get("sub"), "unverified account")
        return digest(canonical([self.host, self._data["sub"], self._data["client"]]))

    def begin(self, port):
        return Attempt(
            self.host, port, self._data.get("client"), consent=self.connected and not self.enabled
        )

    def _save(self, item):
        self.vault.put(self.label, item, create=not self._data)
        self._data = item
        self.generation += 1

    def complete(self, attempt, path):
        form = attempt.consume(path)
        if not self._data:
            # Retain an issued registration even if the single-use code has expired.
            self._save(dict(client=form["client_id"], host=self.host))
        require(form["client_id"] == self._data["client"], "registration switched")
        self._accept(network.request("exchange", data=form), attempt.nonce, refresh=False)
        if not self.enabled:
            raise Halt("permission")

    def _accept(self, obj, nonce, *, refresh):
        old = self._data
        client = old["client"]
        initial = not refresh
        token = obj.get("id_token")
        if token or initial:
            sub = identity(token, client, nonce, refresh=refresh)
            if old.get("sub") and old["sub"] != sub:
                raise Halt("account-changed")
        else:
            sub = old["sub"]
        scopes = obj.get("scope", obj.get("scopes"))
        if scopes is None and refresh:
            scopes = old["scopes"]
        if isinstance(scopes, str):
            scopes = scopes.split()
        if scopes is None:
            scopes = []
        require(
            type(scopes) is list and all(type(v) is str for v in scopes), "invalid granted scopes"
        )
        access = obj["access_token"]
        renewable = obj.get("refresh_token", old.get("refresh") if refresh else None)
        require(
            obj["token_type"].lower() == "bearer"
            and type(access) is str
            and access
            and not access.startswith("sk-")
            and type(obj["expires_in"]) is int
            and obj["expires_in"] > 0
            and (not allowed(scopes) or (type(renewable) is str and renewable)),
            "unusable grant",
        )
        self._save(
            dict(
                client=client,
                host=self.host,
                sub=sub,
                nonce=nonce,
                scopes=scopes,
                access=access,
                refresh=renewable,
                id=token or old.get("id"),
                expires=time.time() + obj["expires_in"],
            )
        )

    def _forget(self):
        self._save({k: self._data[k] for k in ("host", "client", "sub") if k in self._data})

    def access(self, *, refresh=True):
        if not self.enabled:
            raise Halt("permission" if self.connected else "sign-in")
        if self.expiry <= time.time() + 120:
            if not refresh:
                raise Halt("expired")
            old = self._data
            if old.get("rotating"):
                raise Halt("renewal-uncertain")
            # A crash after sending the rotating token must never cause it to be sent again.
            self._save(dict(old, rotating=True))
            try:
                form = dict(
                    client_id=old["client"],
                    resource=RESOURCE,
                    grant_type="refresh_token",
                    refresh_token=old["refresh"],
                )
                obj = network.request("exchange", data=form)
                self._accept(obj, old["nonce"], refresh=True)
            except Halt as e:
                if e.category in ("invalid-grant", "auth"):
                    self._forget()
                raise
        if not self.enabled or self.expiry <= time.time() + 120:
            raise Halt("expired")
        return self._data["access"]

    def disconnect(self):
        if not self.connected:
            return True
        confirmed = False
        try:
            if self._data.get("refresh"):
                metadata()
                form = dict(
                    client_id=self._data["client"],
                    token_type_hint="refresh_token",
                    token=self._data["refresh"],
                )
                network.request("revoke", data=form)
                confirmed = True
        except Exception:
            confirmed = False
        finally:
            self._forget()
        return confirmed
