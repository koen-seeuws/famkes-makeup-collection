// Hands the pictures chosen in a file input, or downloaded from a URL, to .NET one by one, made smaller first.

/** Opens the browser's file picker (or the camera, for an input with "capture"). */
export function open(input) {
    input.click();
}

/** The files chosen in the input. The input is emptied, so the same file can be chosen again. */
export function takeFiles(input) {
    const files = [...input.files];
    input.value = "";
    return pictures(files);
}

/** A picture .NET downloaded, to handle like a chosen file. */
export function takeDownload(bytes, type, name) {
    return pictures([new File([bytes], name, { type })]);
}

/** The URLs handed out by show(). */
const shown = new Set();

/** Lets go of the pictures shown by URL: until then, the browser keeps them in memory. */
export function forget() {
    shown.forEach(url => URL.revokeObjectURL(url));
    shown.clear();
}

function pictures(files) {
    const shrunk = [];
    return {
        names: () => files.map(file => file.name),
        shrink: async (index, maxSize) => shrunk[index] = await shrink(files[index], maxSize),
        /** A URL that shows a picture shrunk before, until forget(). */
        show: index => {
            const url = URL.createObjectURL(shrunk[index]);
            shown.add(url);
            return url;
        }
    };
}

/**
 * Redraws a picture at most maxSize pixels wide and high. That also turns it upright, converts what only this browser
 * can read (e.g. an iPhone's HEIC), and leaves out what the camera wrote in the file, like where it was taken.
 * Fails when the browser cannot read the file as a picture.
 */
async function shrink(file, maxSize) {
    const url = URL.createObjectURL(file);
    try {
        const image = new Image();
        image.src = url;
        await image.decode();

        const scale = Math.min(1, maxSize / Math.max(image.naturalWidth, image.naturalHeight));
        const canvas = document.createElement("canvas");
        canvas.width = Math.max(1, Math.round(image.naturalWidth * scale));
        canvas.height = Math.max(1, Math.round(image.naturalHeight * scale));
        const context = canvas.getContext("2d");

        // PNGs may be see-through, which JPEG can't be: what is see-through in e.g. a WebP becomes white, not black.
        const type = file.type === "image/png" ? "image/png" : "image/jpeg";
        if (type === "image/jpeg") {
            context.fillStyle = "white";
            context.fillRect(0, 0, canvas.width, canvas.height);
        }
        context.drawImage(image, 0, 0, canvas.width, canvas.height);

        const blob = await new Promise(resolve => canvas.toBlob(resolve, type, 0.85));
        if (!blob)
            throw new Error(`${file.name} could not be converted.`);
        return blob;
    } finally {
        URL.revokeObjectURL(url);
    }
}
