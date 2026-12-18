window.sizeHelper = {
  getElementHeight: function (element) {
    if (element) {
      return element.offsetHeight;
    }
    return 0;
  },
  getElementHeightById: function (id) {
    const el = document.getElementById(id);
    return el ? el.offsetHeight : 0;
  },
  getElementWidthById: function (id) {
    const el = document.getElementById(id);
    return el ? el.offsetWidth : 0;
  }
};
