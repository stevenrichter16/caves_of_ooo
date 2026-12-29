import json, sys
from pathlib import Path
import asyncio
from mcp import ClientSession
from mcp.client.streamable_http import streamable_http_client as streamablehttp_client

async def main():
    async with streamablehttp_client("http://127.0.0.1:8080/mcp") as (reader, writer):
        async with ClientSession(reader, writer) as session:
            await session.initialize()
            await session.call_tool("set_active_instance", {"instance":"caves-of-ooo@4f5664cceff9ea5e"})
            code = Path(sys.argv[1]).read_text()
            guard = 'if(Application.dataPath!="/Users/steven/caves-of-ooo/Assets"||Application.isBatchMode)throw new System.InvalidOperationException("Wrong editor"); '
            result = await session.call_tool("execute_code", {"action":"execute","code":guard+code})
            for item in result.content:
                if item.type == "text":
                    print(item.text)
            if result.is_error or any(item.type == "text" and not json.loads(item.text).get("success", True) for item in result.content):
                raise SystemExit(2)

asyncio.run(main())
