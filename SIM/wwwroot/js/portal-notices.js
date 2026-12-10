const noticeMenu = document.querySelector(".notice-menu");
let noticeTimer;

noticeMenu?.addEventListener("toggle", () => {
    window.clearTimeout(noticeTimer);
    if (!noticeMenu.open) return;

    noticeTimer = window.setTimeout(() => {
        if (noticeMenu.querySelector(".notice-panel").contains(document.activeElement)) {
            noticeMenu.querySelector("summary").focus();
        }
        noticeMenu.open = false;
    }, 7000);
});
