window.schoolsNet = {
    setDocumentLang: function (lang) {
        if (typeof lang === "string" && lang.length > 0) {
            document.documentElement.lang = lang;
        }
    },
    downloadFile: function (fileName, contentType, base64) {
        const binary = atob(base64);
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) {
            bytes[i] = binary.charCodeAt(i);
        }
        const blob = new Blob([bytes], { type: contentType || "application/octet-stream" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = fileName || "download";
        link.click();
        URL.revokeObjectURL(url);
    }
};
