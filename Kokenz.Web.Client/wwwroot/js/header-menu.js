(() => {
  const toggleSelector = "[data-menu-toggle][data-menu-target]";
  const toggles = Array.from(document.querySelectorAll(toggleSelector));
  if (!toggles.length) {
    return;
  }

  const getTarget = (toggle) => {
    const targetSelector = toggle.getAttribute("data-menu-target");
    if (!targetSelector) {
      return null;
    }
    return document.querySelector(targetSelector);
  };

  const setExpanded = (toggle, target, isOpen) => {
    target.classList.toggle("show", isOpen);
    toggle.setAttribute("aria-expanded", isOpen ? "true" : "false");
  };

  const wireToggle = (toggle, target) => {
    toggle.addEventListener("click", (event) => {
      event.preventDefault();
      const isOpen = target.classList.contains("show");
      setExpanded(toggle, target, !isOpen);
    });

    const closeTargets = target.querySelectorAll("a, button");
    closeTargets.forEach((element) => {
      element.addEventListener("click", () => setExpanded(toggle, target, false));
    });
  };

  toggles.forEach((toggle) => {
    const target = getTarget(toggle);
    if (!target) {
      return;
    }
    wireToggle(toggle, target);
  });

  document.addEventListener("click", (event) => {
    toggles.forEach((toggle) => {
      const target = getTarget(toggle);
      if (!target || !target.classList.contains("show")) {
        return;
      }
      if (toggle.contains(event.target) || target.contains(event.target)) {
        return;
      }
      setExpanded(toggle, target, false);
    });
  });
})();
