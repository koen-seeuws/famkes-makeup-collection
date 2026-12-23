/** Puts the focus in the first field of the form around an element that is not filled in right. */
export function focusFirstInvalid(inForm) {
    const field = inForm?.closest("form")?.querySelector('[aria-invalid="true"]');
    field?.focus({ preventScroll: true });
    // In the middle, so its label and what is wrong with it can be seen too.
    field?.scrollIntoView({ block: "center" });
}
