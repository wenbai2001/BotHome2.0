mergeInto(LibraryManager.library, {
  DualCity_OpenNoteInput: function (gameObjectPtr, methodPtr, initialTextPtr) {
    var goName = UTF8ToString(gameObjectPtr);
    var methodName = UTF8ToString(methodPtr);
    var initialText = UTF8ToString(initialTextPtr);
    if (typeof window.DualCityOpenNoteInput === "function") {
      window.DualCityOpenNoteInput(goName, methodName, initialText);
    }
  },
  DualCity_ShowToast: function (textPtr) {
    var text = UTF8ToString(textPtr);
    if (typeof window.DualCityShowToast === "function") {
      window.DualCityShowToast(text);
    }
  }
});
