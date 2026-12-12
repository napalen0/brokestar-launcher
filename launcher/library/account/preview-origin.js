"use strict";
// Direct HTTP is for a developer opening the account pages outside WebView2.
function accountPreviewOrigin(location) {
  const loopback = host => host === "localhost" || host === "[::1]" || /^127(?:\.\d{1,3}){3}$/.test(host);
  if (location.protocol !== "file:" && !loopback(location.hostname)) return "";
  try {
    const raw = new URLSearchParams(location.search).get("api") || "http://127.0.0.1:7790";
    const url = new URL(raw);
    if (!["http:", "https:"].includes(url.protocol) || !loopback(url.hostname) ||
        url.username || url.password || url.pathname !== "/" || url.search || url.hash) return "";
    return url.origin;
  } catch {
    return "";
  }
}
