mergeInto(LibraryManager.library, {
  // Device pixel ratio is needed to convert Unity's physical canvas size into
  // browser CSS pixels, so UI text stays readable on phones and retina screens.
  CamaanStore_GetDevicePixelRatio: function () {
    return (typeof window !== 'undefined' && window.devicePixelRatio) || 1;
  }
});
