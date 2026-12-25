import { toast } from "sonner";
import { getTranslation } from "@/i18n";

/**
 * navigator.clipboard requires HTTPS or localhost. On plain HTTP (Docker without TLS), the legacy
 * execCommand is used instead.
 */
const copyToClipboard = (text: string) => {
    const onCopied = () => toast.success(getTranslation("activity.link_copied"));

    const execCommandCopy = () => {
        const textarea = document.createElement("textarea");
        textarea.value = text;
        textarea.style.position = "fixed";
        textarea.style.opacity = "0";
        document.body.appendChild(textarea);
        textarea.focus();
        textarea.select();
        document.execCommand("copy");
        document.body.removeChild(textarea);
        onCopied();
    };

    if (navigator.clipboard) {
        navigator.clipboard.writeText(text).then(onCopied).catch(execCommandCopy);
    } else {
        execCommandCopy();
    }
};

/** Opens the share sheet of the device when there is one, and copies the link otherwise. */
export const shareLink = (title: string, url: string) => {
    if (!navigator.share) {
        copyToClipboard(url);
        return;
    }

    navigator.share({ title, text: title, url }).catch((error) => {
        // Closing the sheet is not a failure.
        if (error?.name !== "AbortError") copyToClipboard(url);
    });
};
