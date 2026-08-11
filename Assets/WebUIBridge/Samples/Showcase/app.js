// WebUI Bridge Sample App Interactivity
console.log("[WebUI JS Log] Sample Showcase Initialized...");

document.addEventListener("DOMContentLoaded", function () {
    const statusText = document.getElementById("status-text");
    const playerInput = document.getElementById("player-input");
    const chkSound = document.getElementById("chk-sound");

    const btnPlay = document.getElementById("btn-play");
    if (btnPlay) {
        btnPlay.addEventListener("click", function () {
            const name = playerInput ? playerInput.value || "Hero" : "Hero";
            console.log("[WebUI JS Log] Start Game Clicked by: " + name);
            if (statusText) {
                statusText.innerText = "🚀 Launching Adventure for " + name + "...";
            }
        });
    }

    const btnSettings = document.getElementById("btn-settings");
    if (btnSettings) {
        btnSettings.addEventListener("click", function () {
            console.log("[WebUI JS Log] Settings Clicked");
            if (statusText) {
                statusText.innerText = "⚙️ Opening Game Configuration Menu...";
            }
        });
    }

    const btnQuit = document.getElementById("btn-quit");
    if (btnQuit) {
        btnQuit.addEventListener("click", function () {
            console.log("[WebUI JS Log] Quit Clicked");
            if (statusText) {
                statusText.innerText = "👋 Thanks for playing! Exiting Game...";
            }
        });
    }

    if (chkSound) {
        chkSound.addEventListener("change", function (e) {
            console.log("[WebUI JS Log] Spatial Audio Toggled: " + e.target.checked);
            if (statusText) {
                statusText.innerText = "🔊 Spatial Audio FX " + (e.target.checked ? "Enabled" : "Disabled");
            }
        });
    }
});
