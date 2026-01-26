let visibilityId = 0;
const visibilityObservers = new Map();

/**
 * Normalizes a selector or element input into a flat array of elements.
 *
 * @param {string|Element|Element[]|null} target - Selector, element, or element collection.
 * @returns {Element[]} A flat array of elements (empty when nothing matches).
 */
function normalizeElements(target) {
  if (!target) {
    return [];
  }
  if (typeof target === "string") {
    return Array.from(document.querySelectorAll(target));
  }
  if (Array.isArray(target)) {
    return target;
  }
  return [target];
}

/**
 * Observes visibility for one or more elements and optionally applies a class or invokes a .NET callback.
 *
 * @param {string|Element|Element[]} target - Selector, element, or collection to observe.
 * @param {any|null} dotnetRef - Optional .NET reference for interop callbacks.
 * @param {string|null} callbackName - Optional .NET method name to invoke on visibility.
 * @param {object} options - Observer options.
 * @param {Element|null} [options.root] - Optional root element for the observer.
 * @param {string} [options.rootMargin] - Root margin string for IntersectionObserver.
 * @param {number} [options.threshold] - Visibility threshold from 0 to 1.
 * @param {boolean} [options.once] - Whether to unobserve after the first intersection.
 * @param {string|null} [options.applyClass] - Class to add when element is visible.
 * @returns {number} A subscription id (0 when nothing is observed).
 */
export function observeVisibility(target, dotnetRef, callbackName, options = {}) {
  const root = options.root ?? null;
  const rootMargin = options.rootMargin ?? "0px";
  const threshold = options.threshold ?? 0.2;
  const once = options.once ?? true;
  const applyClass = options.applyClass ?? null;

  const elements = normalizeElements(target);
  if (!elements.length) {
    return 0;
  }

  const observer = new IntersectionObserver((entries) => {
    for (const entry of entries) {
      if (!entry.isIntersecting) {
        continue;
      }

      if (applyClass) {
        entry.target.classList.add(applyClass);
      }

      if (dotnetRef && callbackName) {
        dotnetRef.invokeMethodAsync(callbackName, entry.target.id || null);
      }

      if (once) {
        observer.unobserve(entry.target);
      }
    }
  }, { root, rootMargin, threshold });

  for (const el of elements) {
    if (el) {
      observer.observe(el);
    }
  }

  const id = ++visibilityId;
  visibilityObservers.set(id, { observer, elements });
  return id;
}

/**
 * Stops and removes a previously registered visibility observer by id.
 *
 * @param {number} id - Subscription id returned by observeVisibility.
 * @returns {void}
 */
export function unobserveVisibility(id) {
  const record = visibilityObservers.get(id);
  if (!record) {
    return;
  }

  for (const el of record.elements) {
    if (el) {
      record.observer.unobserve(el);
    }
  }
  record.observer.disconnect();
  visibilityObservers.delete(id);
}

/**
 * Returns true when an element is visible by a given percentage threshold.
 *
 * @param {Element|null} target - Element to evaluate.
 * @param {number} [threshold=0.2] - Ratio of visible area required to return true.
 * @returns {boolean} True when the element meets the visibility threshold.
 */
export function isElementVisible(target, threshold = 0.2) {
  const rect = target?.getBoundingClientRect?.();
  if (!rect) {
    return false;
  }

  const height = globalThis.innerHeight || document.documentElement.clientHeight;
  const width = globalThis.innerWidth || document.documentElement.clientWidth;
  const visibleX = Math.max(0, Math.min(rect.right, width) - Math.max(rect.left, 0));
  const visibleY = Math.max(0, Math.min(rect.bottom, height) - Math.max(rect.top, 0));
  const visibleArea = visibleX * visibleY;
  const totalArea = rect.width * rect.height;

  if (totalArea <= 0) {
    return false;
  }

  return visibleArea / totalArea >= threshold;
}

/**
 * Returns true when the user prefers reduced motion.
 *
 * @returns {boolean} True when prefers-reduced-motion is enabled.
 */
export function prefersReducedMotion() {
  const motionOverride = document?.body?.dataset?.motion;
  if (motionOverride === "force") {
    return false;
  }
  if (motionOverride === "reduce") {
    return true;
  }
  if (typeof globalThis.matchMedia !== "function") {
    return false;
  }
  return globalThis.matchMedia("(prefers-reduced-motion: reduce)").matches;
}

/**
 * Removes the hydration class from the body to re-enable transitions.
 *
 * @param {string} [className="app-hydrating"] - Body class to remove.
 * @returns {void}
 */
export function markHydrated(className = "app-hydrating") {
  document.body.classList.remove(className);
}

/**
 * Enables scroll reveal by adding a class when elements intersect the viewport.
 *
 * @param {object} options - Scroll reveal options.
 * @param {string} [options.selector] - CSS selector to watch for reveal.
 * @param {number} [options.threshold] - Intersection threshold.
 * @param {string} [options.applyClass] - Class to add on reveal.
 * @param {string} [options.excludeSelector] - Selector for elements to exclude.
 * @returns {number} A subscription id (0 when nothing is observed).
 */
export function enableScrollReveal(options = {}) {
  const selector = options.selector ?? "[data-anime]";
  const threshold = options.threshold ?? 0.2;
  const applyClass = options.applyClass ?? "appear";
  const excludeSelector = options.excludeSelector ?? ".swiper";

  if (prefersReducedMotion()) {
    document.body.classList.add("no-animation");
    for (const el of document.querySelectorAll(selector)) {
      el.classList.add(applyClass);
    }
    return 0;
  }

  const elements = Array.from(document.querySelectorAll(selector))
    .filter((el) => !el.closest(excludeSelector));

  if (!elements.length) {
    return 0;
  }

  for (const el of elements) {
    if (isElementVisible(el, threshold)) {
      el.classList.add(applyClass);
    }
  }

  document.body.classList.remove("no-animation");

  return observeVisibility(elements, null, null, {
    threshold,
    once: false,
    applyClass
  });
}

let scrollId = 0;
const scrollSubscriptions = new Map();

/**
 * Subscribes to scroll and resize events and streams scroll metrics to .NET.
 *
 * @param {any} dotnetRef - .NET reference used for interop callbacks.
 * @param {string} callbackName - .NET method name to invoke on scroll.
 * @param {object} options - Subscription options.
 * @param {Window|Element|string} [options.root] - Scroll root element or selector.
 * @returns {number} A subscription id.
 */
export function subscribeScroll(dotnetRef, callbackName, options = {}) {
  let root = options.root ?? globalThis;
  if (typeof root === "string") {
    root = document.querySelector(root) || globalThis;
  }

  let lastTop = null;
  let raf = 0;

  const handler = () => {
    if (raf) {
      return;
    }

    raf = requestAnimationFrame(() => {
      raf = 0;

      const scrollTop = root === globalThis
        ? (globalThis.pageYOffset || document.documentElement.scrollTop)
        : root.scrollTop;

      const viewportHeight = root === globalThis
        ? globalThis.innerHeight
        : root.clientHeight;

      const scrollHeight = root === globalThis
        ? document.documentElement.scrollHeight
        : root.scrollHeight;

      let direction = "none";
      if (lastTop !== null) {
        if (scrollTop > lastTop) {
          direction = "down";
        } else if (scrollTop < lastTop) {
          direction = "up";
        }
      }

      lastTop = scrollTop;

      dotnetRef.invokeMethodAsync(callbackName, {
        scrollTop,
        viewportHeight,
        scrollHeight,
        direction
      });
    });
  };

  root.addEventListener("scroll", handler, { passive: true });
  globalThis.addEventListener("resize", handler);
  handler();

  const id = ++scrollId;
  scrollSubscriptions.set(id, { root, handler });
  return id;
}

/**
 * Unsubscribes a scroll listener by id.
 *
 * @param {number} id - Subscription id returned by subscribeScroll.
 * @returns {void}
 */
export function unsubscribeScroll(id) {
  const subscription = scrollSubscriptions.get(id);
  if (!subscription) {
    return;
  }

  subscription.root.removeEventListener("scroll", subscription.handler);
  globalThis.removeEventListener("resize", subscription.handler);
  scrollSubscriptions.delete(id);
}

function createRafThrottle(callback) {
  let raf = 0;
  return () => {
    if (raf) {
      return;
    }

    raf = globalThis.requestAnimationFrame(() => {
      raf = 0;
      callback();
    });
  };
}

let stackScrollId = 0;
const stackScrollSubscriptions = new Map();

/**
 * Resets stack-box transforms and active state.
 *
 * @param {Element[]} boxes - Stack box elements to reset.
 * @param {string} itemSelector - Selector for stack items within each box.
 * @returns {void}
 */
function resetStackBoxes(boxes, itemSelector) {
  for (const box of boxes) {
    box.classList.remove("forward", "reverse");
    const items = Array.from(box.querySelectorAll(itemSelector));
    for (const item of items) {
      item.style.height = "inherit";
      item.classList.remove("active");
    }
  }
}

function getScrollDirection(scrollTop, lastTop) {
  if (scrollTop > lastTop) {
    return "forward";
  }
  if (scrollTop < lastTop) {
    return "reverse";
  }
  return null;
}

function updateStackBox(box, itemSelector, scrollTop, isWide, direction) {
  if (!isWide) {
    resetStackBoxes([box], itemSelector);
    return;
  }

  if (direction) {
    box.classList.toggle("forward", direction === "forward");
    box.classList.toggle("reverse", direction === "reverse");
  }

  const items = Array.from(box.querySelectorAll(itemSelector));
  if (!items.length) {
    return;
  }

  const boxRect = box.getBoundingClientRect();
  const boxHeight = boxRect.height;
  const boxTop = boxRect.top + scrollTop;
  const totalItems = items.length;
  const outerHeight = box.offsetHeight;

  for (let i = 0; i < totalItems - 1; i += 1) {
    const stackHeight = (boxHeight / totalItems) * i;
    if ((scrollTop - boxTop) > stackHeight) {
      let yMove = scrollTop - boxTop - stackHeight;
      if (yMove > outerHeight) {
        yMove = outerHeight;
      }
      items[i].style.height = `calc(100vh - ${yMove}px)`;
      items[i].classList.add("active");
    } else {
      items[i].style.height = "calc(100vh - 0px)";
      items[i].classList.remove("active");
    }
  }
}

/**
 * Enables stack section scroll behavior (shrinking previous panels as you scroll).
 *
 * @param {object} options - Stack scroll options.
 * @param {string} [options.selector] - Selector for stack box containers.
 * @param {string} [options.itemSelector] - Selector for stack items inside each box.
 * @param {number} [options.minWidth] - Minimum viewport width to enable effect.
 * @returns {number} A subscription id (0 when no stack boxes are found).
 */
export function enableStackScroll(options = {}) {
  const selector = options.selector ?? ".stack-box";
  const itemSelector = options.itemSelector ?? ".stack-item";
  const minWidth = options.minWidth ?? 1200;

  const boxes = Array.from(document.querySelectorAll(selector));
  if (!boxes.length) {
    return 0;
  }

  const setStaticLayout = (isStatic) => {
    for (const box of boxes) {
      box.classList.toggle("stack-box--static", isStatic);
    }
  };

  if (prefersReducedMotion()) {
    setStaticLayout(true);
    resetStackBoxes(boxes, itemSelector);
    return 0;
  }

  let lastTop = globalThis.pageYOffset || document.documentElement.scrollTop;

  const update = () => {
    const scrollTop = globalThis.pageYOffset || document.documentElement.scrollTop;
    const isWide = globalThis.innerWidth >= minWidth;
    const direction = getScrollDirection(scrollTop, lastTop);

    setStaticLayout(!isWide);

    for (const box of boxes) {
      updateStackBox(box, itemSelector, scrollTop, isWide, direction);
    }

    lastTop = scrollTop;
  };

  const onScroll = createRafThrottle(update);

  globalThis.addEventListener("scroll", onScroll, { passive: true });
  globalThis.addEventListener("resize", onScroll);
  update();

  const id = ++stackScrollId;
  stackScrollSubscriptions.set(id, { boxes, itemSelector, onScroll });
  return id;
}

/**
 * Disables stack section scroll behavior and resets styles.
 *
 * @param {number} id - Subscription id returned by enableStackScroll.
 * @returns {void}
 */
export function disableStackScroll(id) {
  const subscription = stackScrollSubscriptions.get(id);
  if (!subscription) {
    return;
  }

  globalThis.removeEventListener("scroll", subscription.onScroll);
  globalThis.removeEventListener("resize", subscription.onScroll);
  resetStackBoxes(subscription.boxes, subscription.itemSelector);
  for (const box of subscription.boxes) {
    box.classList.add("stack-box--static");
  }
  stackScrollSubscriptions.delete(id);
}

let parallaxId = 0;
const parallaxSubscriptions = new Map();

/**
 * Parses a transform attribute into a normalized kind/value tuple.
 *
 * @param {string|null} rawValue - Raw attribute value (or CSS transform snippet).
 * @returns {{kind: string, values: number[]}|null} Parsed transform metadata or null.
 */
function parseTransformValue(rawValue) {
  if (!rawValue) {
    return null;
  }

  const transformMatch = /transform:\s*([^;]+)/i.exec(rawValue);
  const value = (transformMatch ? transformMatch[1] : rawValue).trim();

  let match = /translate3d\(\s*([-\d.]+)px,\s*([-\d.]+)px,\s*([-\d.]+)px\s*\)/i.exec(value);
  if (match) {
    return {
      kind: "translate3d",
      values: [Number.parseFloat(match[1]), Number.parseFloat(match[2]), Number.parseFloat(match[3])]
    };
  }

  match = /translateY\(\s*([-\d.]+)px\s*\)/i.exec(value);
  if (match) {
    return { kind: "translateY", values: [Number.parseFloat(match[1])] };
  }

  match = /translateX\(\s*([-\d.]+)px\s*\)/i.exec(value);
  if (match) {
    return { kind: "translateX", values: [Number.parseFloat(match[1])] };
  }

  return null;
}

/**
 * Applies a transform kind/value to an element.
 *
 * @param {Element} el - Element to update.
 * @param {string} kind - Transform type (translate3d, translateX, translateY).
 * @param {number[]} values - Transform values in pixels.
 * @returns {void}
 */
function applyTransform(el, kind, values) {
  if (!el) {
    return;
  }

  if (kind === "translate3d") {
    el.style.transform = `translate3d(${values[0]}px, ${values[1]}px, ${values[2]}px)`;
    return;
  }

  if (kind === "translateX") {
    el.style.transform = `translateX(${values[0]}px)`;
    return;
  }

  el.style.transform = `translateY(${values[0]}px)`;
}

/**
 * Resets parallax transforms to default.
 *
 * @param {Array<{el: Element}>} items - Parallax items to reset.
 * @returns {void}
 */
function resetParallax(items) {
  for (const item of items) {
    if (item.el) {
      item.el.style.transform = "";
    }
  }
}

/**
 * Interpolates between two value arrays by progress.
 *
 * @param {number[]} start - Starting values.
 * @param {number[]} end - Ending values.
 * @param {number} progress - Progress value from 0 to 1.
 * @returns {number[]} Interpolated values.
 */
function interpolateValues(start, end, progress) {
  return start.map((value, index) => value + (end[index] - value) * progress);
}

/**
 * Enables parallax scrolling using data-bottom-top/data-top-bottom transform values.
 *
 * @param {object} options - Parallax options.
 * @param {string} [options.selector] - Selector for parallax elements.
 * @param {number} [options.minWidth] - Minimum viewport width to enable effect.
 * @returns {number} A subscription id (0 when no elements are found).
 */
export function enableParallax(options = {}) {
  const selector = options.selector ?? "[data-bottom-top][data-top-bottom]";
  const minWidth = options.minWidth ?? 0;

  const items = Array.from(document.querySelectorAll(selector))
    .map((el) => {
      const start = parseTransformValue(el.dataset.topBottom);
      const end = parseTransformValue(el.dataset.bottomTop);

      if (!start || !end || start.kind !== end.kind) {
        return null;
      }

      return {
        el,
        kind: start.kind,
        start: start.values,
        end: end.values
      };
    })
    .filter(Boolean);

  if (!items.length) {
    return 0;
  }

  if (prefersReducedMotion()) {
    resetParallax(items);
    return 0;
  }

  const update = () => {
    if (globalThis.innerWidth < minWidth) {
      resetParallax(items);
      return;
    }

    const viewportHeight = globalThis.innerHeight || document.documentElement.clientHeight;
    for (const item of items) {
      const rect = item.el.getBoundingClientRect();
      const total = viewportHeight + rect.height;
      const progress = total > 0
        ? Math.min(Math.max((viewportHeight - rect.top) / total, 0), 1)
        : 0;
      const values = interpolateValues(item.start, item.end, progress);
      applyTransform(item.el, item.kind, values);
    }
  };

  const onScroll = createRafThrottle(update);

  globalThis.addEventListener("scroll", onScroll, { passive: true });
  globalThis.addEventListener("resize", onScroll);
  update();

  const id = ++parallaxId;
  parallaxSubscriptions.set(id, { items, onScroll });
  return id;
}

/**
 * Disables parallax scrolling and clears transforms.
 *
 * @param {number} id - Subscription id returned by enableParallax.
 * @returns {void}
 */
export function disableParallax(id) {
  const subscription = parallaxSubscriptions.get(id);
  if (!subscription) {
    return;
  }

  globalThis.removeEventListener("scroll", subscription.onScroll);
  globalThis.removeEventListener("resize", subscription.onScroll);
  resetParallax(subscription.items);
  parallaxSubscriptions.delete(id);
}
