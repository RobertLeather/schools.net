window.schoolsNet = {
    setDocumentLang: function (lang) {
        if (typeof lang === "string" && lang.length > 0) {
            document.documentElement.lang = lang;
        }
    }
};
