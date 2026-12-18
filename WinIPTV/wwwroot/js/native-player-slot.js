(function () {
  const slots = new Map();

  function publish(slot) {
    const element = slot.element;
    if (!element || !element.isConnected) {
      return;
    }

    const rect = element.getBoundingClientRect();
    const isVisible = rect.width > 2
      && rect.height > 2
      && rect.bottom > 0
      && rect.right > 0
      && rect.left < window.innerWidth
      && rect.top < window.innerHeight;

    slot.dotNet.invokeMethodAsync("UpdateNativePlayerBounds", {
      left: rect.left,
      top: rect.top,
      width: rect.width,
      height: rect.height,
      viewportWidth: window.innerWidth,
      viewportHeight: window.innerHeight,
      isVisible
    }).catch(() => { });
  }

  window.nativePlayerSlot = {
    attach: function (id, element, dotNet) {
      this.detach(id);
      if (!element || !dotNet) {
        return;
      }

      const slot = {
        element,
        dotNet,
        observer: new ResizeObserver(() => publish(slot)),
        onChange: () => publish(slot)
      };

      slot.observer.observe(element);
      window.addEventListener("resize", slot.onChange, true);
      window.addEventListener("scroll", slot.onChange, true);
      slots.set(id, slot);
      requestAnimationFrame(() => publish(slot));
    },

    detach: function (id) {
      const slot = slots.get(id);
      if (!slot) {
        return;
      }

      try { slot.observer.disconnect(); } catch { }
      window.removeEventListener("resize", slot.onChange, true);
      window.removeEventListener("scroll", slot.onChange, true);
      try { slot.dotNet.dispose(); } catch { }
      slots.delete(id);
    },

    refresh: function (id) {
      const slot = slots.get(id);
      if (slot) {
        publish(slot);
      }
    }
  };
})();
