(function () {
  const logs = [];
  const max = 200;

  function pushLog(type, message, stack) {
    logs.push({
      type,
      message: String(message || ""),
      stack: String(stack || ""),
      time: new Date().toISOString(),
    });
    if (logs.length > max) logs.shift();
  }

  window.addEventListener("error", (e) => {
    pushLog("error", e.message || "window.error", e.error && e.error.stack);
  });

  window.addEventListener("unhandledrejection", (e) => {
    pushLog("promise", e.reason && e.reason.toString ? e.reason.toString() : "unhandledrejection", "");
  });

  const originalError = console.error;
  console.error = function (...args) {
    pushLog("console.error", args.join(" "), "");
    originalError.apply(console, args);
  };

  window.devConsole = {
    getLogs: () => logs,
    clear: () => {
      logs.length = 0;
    },
    format: () => JSON.stringify(logs, null, 2),
  };
})();
