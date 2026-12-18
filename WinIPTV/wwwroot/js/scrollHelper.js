window.scrollHelper = {
  saveScrollPosition: function (elementId) {
    const el = document.getElementById(elementId);
    return el ? el.scrollTop : 0;
  },
  restoreScrollPosition: function (elementId, position) {
    const el = document.getElementById(elementId);
    if (el) el.scrollTop = position;
  },
  scrollItemIntoView: function (elementId) {
    const el = document.getElementById(elementId);
    if (el) {
      el.scrollIntoView({ behavior: 'auto', block: 'nearest' });
    }
  },
  setScrollTop: function (elementId, scrollTop) {
    const el = document.getElementById(elementId);
    if (el) {
      el.scrollTop = scrollTop;
      return true;
    }
    return false;
  },
  setScrollTopWhenReady: function (elementId, scrollTop, attempts, delay) {
    return new Promise((resolve) => {
      let attempt = 0;

      function trySetScrollTop() {
        const el = document.getElementById(elementId);
        if (!el) {
          if (attempt++ < attempts) {
            setTimeout(trySetScrollTop, delay);
            return;
          }

          resolve(false);
          return;
        }

        const maxScrollTop = Math.max(0, el.scrollHeight - el.clientHeight);
        if (scrollTop > 0 && maxScrollTop <= 0 && attempt++ < attempts) {
          setTimeout(trySetScrollTop, delay);
          return;
        }

        const targetScrollTop = Math.min(scrollTop, maxScrollTop);
        el.scrollTop = targetScrollTop;

        requestAnimationFrame(() => {
          el.scrollTop = targetScrollTop;
          const reachedTarget = Math.abs(el.scrollTop - targetScrollTop) <= 2;
          if (reachedTarget || attempt++ >= attempts) {
            resolve(true);
            return;
          }

          setTimeout(trySetScrollTop, delay);
        });
      }

      trySetScrollTop();
    });
  },
  setScrollTopSmooth: function (elementId, targetScrollTop) {
    const el = document.getElementById(elementId);
    if (!el) return;

    const startScroll = el.scrollTop;
    const distance = targetScrollTop - startScroll;
    const duration = 50; // ms
    const startTime = performance.now();

    function animateScroll(currentTime) {
      const elapsed = currentTime - startTime;
      const progress = Math.min(elapsed / duration, 1);
      el.scrollTop = startScroll + distance * progress;
      if (progress < 1) {
        requestAnimationFrame(animateScroll);
      }
    }
    requestAnimationFrame(animateScroll);
  },
  scrollByLeft: function (elementId, offset) {
    const el = document.getElementById(elementId);
    if (!el) return false;

    el.scrollBy({ left: offset, behavior: 'smooth' });
    return true;
  },
  scrollChildIntoView: function (containerId, childId) {
    const container = document.getElementById(containerId);
    const child = document.getElementById(childId);
    if (!container || !child) return false;

    const containerRect = container.getBoundingClientRect();
    const childRect = child.getBoundingClientRect();
    if (childRect.left < containerRect.left) {
      container.scrollBy({ left: childRect.left - containerRect.left, behavior: 'auto' });
    } else if (childRect.right > containerRect.right) {
      container.scrollBy({ left: childRect.right - containerRect.right, behavior: 'auto' });
    }

    return true;
  },
  getHorizontalScrollState: function (elementId) {
    const el = document.getElementById(elementId);
    if (!el) {
      return { canScroll: false, atStart: true, atEnd: true };
    }

    const epsilon = 2;
    const canScroll = el.scrollWidth - el.clientWidth > epsilon;
    return {
      canScroll: canScroll,
      atStart: el.scrollLeft <= epsilon,
      atEnd: el.scrollLeft + el.clientWidth >= el.scrollWidth - epsilon
    };
  },
  isElementInViewport: function (elementId) {
    const el = document.getElementById(elementId);
    if (!el) return false;

    const rect = el.getBoundingClientRect();

    return (
      rect.bottom >= 0 &&
      rect.right >= 0 &&
      rect.top <= (window.innerHeight || document.documentElement.clientHeight) &&
      rect.left <= (window.innerWidth || document.documentElement.clientWidth)
    );
  }
}

window.scrollMonitor = {
  attachById: function (elementId, dotNetRef, delay) {
    const el = document.getElementById(elementId);
    if (!el) {
      console.error("scrollMonitor.attachById: Element not found:", elementId);
      return;
    }
    if (!(el instanceof HTMLElement)) {
      console.error("scrollMonitor.attachById: Not an HTML element:", el);
      return;
    }

    let timer = null;

    el.addEventListener('scroll', () => {
      dotNetRef.invokeMethodAsync('OnScroll');

      if (timer !== null) clearTimeout(timer);

      timer = setTimeout(() => {
        dotNetRef.invokeMethodAsync('OnScrollEnd');
      }, delay);
    });
  }
}
