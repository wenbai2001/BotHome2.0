const UPSTREAM = "https://dualcity-sync.1806762783.workers.dev";

export async function onRequest(context) {
  const req = context.request;
  const inUrl = new URL(req.url);
  const targetUrl = UPSTREAM + inUrl.pathname + inUrl.search;

  if (req.method === "OPTIONS") {
    return new Response(null, {
      status: 204,
      headers: {
        "Access-Control-Allow-Origin": "*",
        "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
        "Access-Control-Allow-Headers": "Content-Type",
      },
    });
  }

  const init = {
    method: req.method,
    headers: { "Content-Type": req.headers.get("Content-Type") || "application/json" },
  };
  if (req.method !== "GET" && req.method !== "HEAD") {
    init.body = await req.text();
  }

  const resp = await fetch(targetUrl, init);
  const body = await resp.arrayBuffer();
  return new Response(body, {
    status: resp.status,
    headers: {
      "Content-Type": resp.headers.get("Content-Type") || "application/json; charset=utf-8",
      "Cache-Control": "no-store",
      "Access-Control-Allow-Origin": "*",
    },
  });
}

export default onRequest;
