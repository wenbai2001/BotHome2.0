mergeInto(LibraryManager.library, {
  DualCity_OpenNoteInput: function (gameObjectPtr, methodPtr, initialTextPtr, titlePtr) {
    try {
      var goName = UTF8ToString(gameObjectPtr);
      var methodName = UTF8ToString(methodPtr);
      var initialText = UTF8ToString(initialTextPtr);
      var titleText = UTF8ToString(titlePtr);
      if (typeof window.DualCityOpenNoteInput === "function") {
        window.DualCityOpenNoteInput(goName, methodName, initialText, titleText);
      }
    } catch (e) {
      console.warn("[DualCityBridge] OpenNoteInput error:", e);
    }
  },
  DualCity_ShowToast: function (textPtr) {
    try {
      var text = UTF8ToString(textPtr);
      if (typeof window.DualCityShowToast === "function") {
        window.DualCityShowToast(text);
      }
    } catch (e) {
      console.warn("[DualCityBridge] ShowToast error:", e);
    }
  },
  // Returns plain int (0=none, 1=hz, 2=sg) to avoid _malloc / Emscripten heap issues in Unity 6
  DualCity_GetUrlRoleCode: function () {
    try {
      var params = new URLSearchParams(window.location.search);
      var role = (params.get("role") || "").toLowerCase();
      if (role === "hz" || role === "hangzhou") return 1;
      if (role === "sg" || role === "singapore") return 2;
    } catch (e) {}
    return 0;
  }
});
