mergeInto(LibraryManager.library, {
  BallBlast_EmitUiEvent: function (eventNamePtr, payloadJsonPtr) {
    var name = UTF8ToString(eventNamePtr);
    var jsonStr = UTF8ToString(payloadJsonPtr);
    try {
      var detail = jsonStr ? JSON.parse(jsonStr) : {};
      if (typeof window !== 'undefined' && window.BallBlastUI && typeof window.BallBlastUI.onEvent === 'function') {
        window.BallBlastUI.onEvent(name, detail);
      } else if (typeof window !== 'undefined') {
        window.dispatchEvent(new CustomEvent('ballblast-ui', { detail: { type: name, data: detail } }));
      }
    } catch (e) {
      console.error('BallBlast_EmitUiEvent error:', e);
    }
  }
});
