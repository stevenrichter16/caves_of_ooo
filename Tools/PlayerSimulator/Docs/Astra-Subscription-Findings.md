# Astra subscription study · evidence and decision

## Original transport, 23 December 2026

The original subscription condition stopped at its synthetic pilot. The first request to the public Responses endpoint returned **HTTP 400** with `param=prompt_cache_options` in 0.546 seconds. No recognized error code, completion, token counts or allowance measurement was available. This identifies the rejected field for this request. It does not prove that every possible value is unsupported.

* At revision `8a8fca4c4c40eb48815ce5810202f96505d64f9d`, the controller reserved one slot at 06:49:03 UTC. Both the private journal and the separate Keychain counter recorded one. The terminal receipt survives a new-process replay. No retries, additional API spend, game starts or keys.
* The signed identity, granted plan scopes and account-specific listing of `gpt-6.3-astra` passed. The owner attested to disabled credits and a cap of 10% or less. The simulator has no independent readback of those account settings.
* Offline, both 80-decision histories matched the saved fingerprints and generation receipts. The 34 fixed requests matched their registration. See the [proof digests](Phase-Ledger.md#s11--exact-construction-passed) and [gates](Astra-Subscription-Protocol.md).
* A listed model and matching request construction cannot establish actual two-image support, structured output, effort, tier, effective detail, gameplay behavior or latency. This failure supplies no evidence about Astra's ability to investigate or adapt. It supplies no dollar-to-allowance conversion.

### Why a change requires a new condition

The six-way API body requested explicit caching without breakpoints. [OpenAI's caching guide](https://developers.openai.com/api/docs/guides/prompt-caching) describes how this disables cache reads and writes. [The standard Responses reference](https://developers.openai.com/api/reference/resources/responses/methods/create) describes an implicit default when the field is omitted. The [plan preview](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations) does not establish identical cache semantics for this account. There is no documented equivalent plan-specific switch that I could verify. Neither disabling storage nor omitting prior response IDs proves caches are disabled.

The smallest proposed change is to omit that single field and mark caching as provider-controlled. Keep each request stateless and otherwise identical. Measure any returned cache counters and consider potential reuse in timing, exposure and dialogue interpretation. An unknown counter is not zero. Follow [OpenAI's error guidance](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery) and keep the rejected condition closed. A second pilot requires separate owner authorization and consumes another slot.

## A1 · provider-controlled caching

The owner authorized the separate A1 attempt after the original field rejection. The controller constructed the same player input and omitted only the cache object. The new request ended after 2.661 seconds with a generic transport failure. The client did not retain enough diagnostic information to distinguish an HTTP framing issue, service interruption or local processing error. It is possible the provider processed the request. There is no evidence that caching caused this failure. The request was counted in full and never replayed.

Subsequent offline checks exercised the actual Python HTTP decoder with complete, fragmented, gzip and deflate streams, truncated chunking, excessive decompression, unexpected encodings and a simulated peer reset. The diagnostics retain only local categories, numeric sizes and a few allow-listed protocol fields. This improves future diagnosis and does not identify the past failure.
