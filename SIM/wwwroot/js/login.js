const passwordInput = document.getElementById("password");
const passwordToggle = document.getElementById("password-toggle");
passwordToggle.hidden = false;
passwordToggle.addEventListener("click", () => {
    const showPassword = passwordInput.type === "password";
    passwordInput.type = showPassword ? "text" : "password";
    const action = showPassword ? "Hide" : "Show";
    passwordToggle.textContent = action;
    passwordToggle.setAttribute("aria-label", action + " password");
});
