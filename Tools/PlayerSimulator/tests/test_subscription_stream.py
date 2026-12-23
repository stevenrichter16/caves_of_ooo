import json
import unittest
from dataclasses import replace

from player_sim.controls import tap
from player_sim.storage import canonical
from subscription import plan, stream


def event(name, **fields):
    return b"event: " + name.encode() + b"\ndata: " + canonical({"type": name, **fields}) + b"\n\n"


def completed(message=None, **updates):
    body = dict(
        model=plan.MODEL,
        status="completed",
        service_tier="default",
        reasoning={"effort": "low"},
        store=False,
        prompt_cache_options={"mode": "explicit"},
        output=[
            {"type": "reasoning", "summary": "never-save"},
            {
                "type": "message",
                "role": "assistant",
                "content": [
                    {
                        "type": "output_text",
                        "text": message if message is not None else json.dumps(tap("B")),
                    }
                ],
            },
        ],
    )
    return event("response.completed", response={**body, **updates})


class Stream(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.req, cls.wire = plan.checked(plan.pilot(), "curious", plan.PILOT)
        cls.delta = event("response.output_text.delta", delta=json.dumps(tap("B")))

    def rejected(self, *bodies):
        for i, body in enumerate(bodies):
            with self.subTest(i=i):
                result = stream.parse(self.req, body)
                self.assertTrue(result.get("fault"))
                self.assertNotIn("action", result)

    def test_only_complete_valid_result(self):
        body = b": keepalive\n\n" + self.delta + completed() + b"data: [DONE]\n\n"
        result = stream.parse(self.req, body.replace(b"\n", b"\r\n"))
        self.assertEqual(result["action"], tap("B"))
        self.assertTrue(result["completed"])
        self.assertIsNone(result["usage"])
        self.assertEqual(result["echo"]["input"], "unknown")
        self.assertEqual(result["echo"]["reasoning.effort"], "match")
        self.assertNotIn("never-save", str(result))
        self.assertIsNone(result["fault"])
        self.assertEqual(stream.parse(self.req, completed())["action"], tap("B"))

    def test_prototype_negatives(self):
        self.rejected(
            self.delta,
            self.delta + event("response.failed"),
            event("response.incomplete"),
            completed() + completed(),
            completed('{"kind":"tap","keys":["B","Q"]}'),
            completed('{"kind":"tap","keys":["A"],"keys":["B"]}'),
        )

    def test_metadata_is_never_an_answer(self):
        notification = event("response.metadata", metadata={"private": "never-save"})
        result = stream.parse(self.req, notification + completed())
        self.assertEqual(result["metadata_events"], 1)
        self.assertNotIn("never-save", str(result))
        self.rejected(
            notification,
            completed() + notification,
            event("response.metadata", headers={"openai-model": "gpt-other"}) + completed(),
            event("response.metadata", metadata={}, error="no") + completed(),
            event("response.metadata", metadata={"refusal": "no"}) + completed(),
            event("response.metadata", metadata={}, output=tap("X")) + completed(),
        )

    def test_failed_reader_outline_keeps_no_untrusted_text_or_action(self):
        bad = event("response.unknownprivate.usage", secret="hidden") + completed(
            usage={"total_tokens": 123}
        )
        self.assertEqual(stream.parse(self.req, bad)["fault"], "unexpected-event")
        extra = stream.diagnostic(self.req, bad)
        self.assertEqual(extra["outline"], ["response-other-usage", "response-completed"])
        self.assertEqual(extra["usage"]["total_tokens"], 123)
        self.assertEqual(extra["terminals"], 1)
        for field in ("unknownprivate", "secret", "hidden", "never-save", "action", "tap"):
            self.assertNotIn(field, str(extra))

    def test_malformed_or_trailing_event(self):
        success = completed()
        self.rejected(
            b"",
            b"data: [DONE]\n\n",
            success[:-1],
            success[:-3],
            success + b"x",
            success + b"data: [DONE]\n\n" + event("error"),
            success + event("response.failed"),
            success + self.delta,
            success.replace(b"data:", b"\xffdata:"),
            success.replace(b"event: response.completed", b"event: error"),
            success.replace(b'"status":', b'"status":"failed","status":'),
            success.replace(b"data: ", b"data: NaN"),
            completed(status="incomplete"),
            self.delta + completed(json.dumps(tap("A"))),
            event("response.refusal.delta", delta="no") + success,
            event("response.function_call_arguments.done") + success,
            b"id: first\n" + self.delta + b"id: first\n" + success,
            b"x" * (stream.MAX + 1),
        )

    def test_duplication_and_sequence(self):
        a = event(
            "response.created", response={"id": "a", "status": "in_progress"}, sequence_number=1
        )

        def seq(n):
            return completed().replace(b"data: {", f'data: {{"sequence_number":{n},'.encode())

        self.rejected(
            a + seq(1),
            a + seq(3),
            a + completed(),
            a + a + seq(2),
            (self.delta * 2) + completed(),
            a + seq(2).replace(b'"model":', b'"id":"b","model":'),
        )
        self.assertEqual(stream.parse(self.req, a + seq(2))["action"], tap("B"))

    def test_model_and_capabilities(self):
        for field in (
            {"model": "gpt-other"},
            {"model": None},
            {"reasoning": {"effort": "high"}},
            {"service_tier": "priority"},
            {"store": True},
            {"store": 0},
            {"text": {"format": {"type": "text"}}},
            {"prompt_cache_options": {"mode": "auto"}},
            {"previous_response_id": "secret"},
            {"reasoning_effort": "medium"},
            {"tools": [{"type": "web_search"}]},
            {"input": [{"role": "user", "content": []}]},
        ):
            result = stream.parse(self.req, completed(**field))
            self.assertEqual(result["fault"], "settings")
            self.assertNotIn("action", result)
        settings = json.loads(self.wire)
        result = stream.parse(self.req, completed(input=settings["input"], text=settings["text"]))
        self.assertEqual(result["echo"]["input"], "match")

    def test_lifecycle_requires_consistent_final_item_and_text(self):
        text = json.dumps(tap("B"))
        part = {"type": "output_text", "text": text}
        message = dict(type="message", id="m", role="assistant", status="completed", content=[part])
        first = (
            event("response.created", response=dict(id="r", status="queued"))
            + event("response.queued", response=dict(id="r", status="queued"))
            + event("response.in_progress", response=dict(id="r", status="in_progress"))
            + event(
                "response.output_item.added", item=dict(message, content=[], status="in_progress")
            )
            + event("response.content_part.added", part=dict(part, text=""), item_id="m")
            + self.delta
            + event("response.output_text.done", text=text, item_id="m")
        )
        last = (
            event("response.content_part.done", part=part, item_id="m")
            + event("response.output_item.done", item=message)
            + completed(id="r", output=[message], input=[], reasoning=None, reasoning_effort="low")
        )
        result = stream.parse(self.req, first + last)
        self.assertEqual(result["action"], tap("B"))
        self.assertEqual(result["echo"]["input"], "unknown")
        self.assertEqual(result["echo"]["reasoning.effort"], "match")
        alternate = dict(message, content=[dict(part, text=json.dumps(tap("A")))])
        self.rejected(
            first,
            first + last.replace(b'"id":"m"', b'"id":"different"'),
            first + event("response.output_item.done", item=alternate) + completed(),
            first + event("response.content_part.done", part=alternate["content"][0]) + completed(),
            first
            + event("response.output_item.done", item=dict(message, status="incomplete"))
            + completed(),
            first + event("response.output_item.done", item=message) + last,
            first + completed(output=[alternate]),
        )

    def test_no_guesses_or_extra_results(self):
        self.rejected(
            *(
                completed(x)
                for x in (
                    "invalid",
                    "{}",
                    "null",
                    "[]",
                    '{"value":NaN}',
                    '{"kind":"stop","keys":["A"]}',
                    '{"kind":"tap","keys":["Meta"]}',
                    '{"kind":"pause","keys":[],"why":0}',
                    '{"kind":"tap","keys":["A","LeftShift"]}',
                    '{"kind":"tap","keys":[]}',
                )
            )
        )
        item = {
            "type": "message",
            "role": "assistant",
            "content": [{"type": "output_text", "text": json.dumps(tap("B"))}],
        }
        self.rejected(
            completed(output=[]),
            completed(output=[item, item]),
            completed(output=[dict(item, status="incomplete")]),
            completed(output=[dict(item, content=item["content"] * 2)]),
            completed(output=[dict(item, content=[{"type": "refusal"}])]),
            completed(output=[dict(item, role="user")]),
        )
        for action in (
            {"kind": "pause", "keys": []},
            {"kind": "stop", "keys": []},
            tap("LeftShift", "Comma"),
        ):
            self.assertEqual(
                stream.parse(self.req, completed(json.dumps(action)))["action"], action
            )
        probe = replace(self.req, probe=True)
        result = stream.parse(probe, completed('{"answer":"Cannot tell."}'))
        self.assertEqual(result["action"], {"answer": "Cannot tell."})
        self.assertEqual(stream.parse(probe, completed())["fault"], "invalid")

    def test_token_usage_is_separate(self):
        data = dict(
            input_tokens=100,
            output_tokens=20,
            total_tokens=120,
            output_tokens_details={"reasoning_tokens": 5},
            untrusted="never-save",
        )
        result = stream.parse(self.req, completed(usage=data))
        self.assertEqual(result["usage"]["total_tokens"], 120)
        self.assertIsNone(result["usage"]["cached_tokens"])
        self.assertNotIn("never-save", str(result))
        self.rejected(
            completed(usage=dict(data, total_tokens=119)),
            completed(usage=dict(data, output_tokens=True)),
        )

    def test_fault_metadata_allowlist(self):
        error = dict(
            code="subscription_sharing_usage_limit_exceeded", message="secret", param="secret"
        )
        failed = event("response.failed", response={"error": error})
        for body in (self.delta + failed, event("error", **error), completed(error=error)):
            result = stream.parse(self.req, body)
            self.assertEqual(result["fault"], "quota")
            self.assertNotIn("action", result)
            self.assertNotIn("secret", str(result))
        f = stream.failure(
            400,
            {
                "error": {
                    "code": "subscription_sharing_unsupported_capability",
                    "param": "prompt_cache_options",
                }
            },
        )
        self.assertEqual((f["fault"], f["param"]), ("unsupported", "prompt_cache_options"))
        self.assertEqual(stream.failure(401, {})["fault"], "auth")
        self.assertEqual(stream.failure(429, {})["fault"], "limit")
        self.assertEqual(stream.failure(403, {})["fault"], "permission")
