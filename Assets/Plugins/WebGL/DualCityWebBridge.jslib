mergeInto(LibraryManager.library, {
  DualCity_OpenNoteInput: function (gameObjectPtr, methodPtr, initialTextPtr, titlePtr) {
    var goName = UTF8ToString(gameObjectPtr);
    var methodName = UTF8ToString(methodPtr);
    var initialText = UTF8ToString(initialTextPtr);
    var titleText = UTF8ToString(titlePtr);
    if (typeof window.DualCityOpenNoteInput === "function") {
      window.DualCityOpenNoteInput(goName, methodName, initialText, titleText);
    }
  },
  DualCity_ShowToast: function (textPtr) {
    var text = UTF8ToString(textPtr);
    if (typeof window.DualCityShowToast === "function") {
      window.DualCityShowToast(text);
    }
  },
  DualCity_GetUrlRole: function () {
    var role = "";
    try {
      var params = new URLSearchParams(window.location.search);
      role = (params.get("role") || "").toLowerCase();
    } catch (e) {}
    var bufferSize = lengthBytesUTF8(role) + 1;
    var buffer = _malloc(bufferSize);
    stringToUTF8(role, buffer, bufferSize);
    return buffer;
  }
});
