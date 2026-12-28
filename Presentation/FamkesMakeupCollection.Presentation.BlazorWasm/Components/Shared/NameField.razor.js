/**
 * Whether the text of the field somebody is typing in can be replaced right now, asked while it changes. In the middle, the
 * cursor would jump to the end. Dictation and keyboards that work on a whole word, like the one of Android, repeat letters
 * when the text changes meanwhile, so only a letter that is typed and text that is pasted count.
 */
export function canReplaceText() {
    const { inputType, data, isComposing, target } = window.event ?? {};
    const isDone = inputType === "insertFromPaste" || (inputType === "insertText" && data?.length === 1);
    return isDone && !isComposing && target.selectionEnd === target.value.length;
}
