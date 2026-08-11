console.log("[PRIMO Main Menu] Engine Initialized...");

var statusBanner = document.getElementById("statusBanner");
var playBtn = document.getElementById("playBtn");
var settingsBtn = document.getElementById("settingsBtn");
var quitBtn = document.getElementById("quitBtn");

var twitterBtn = document.getElementById("twitterBtn");
var instagramBtn = document.getElementById("instagramBtn");
var discordBtn = document.getElementById("discordBtn");

if (playBtn) {
    playBtn.addEventListener("click", function() {
        console.log("[PRIMO Menu] Play Button Clicked!");
        if (statusBanner) statusBanner.textContent = "Starting Game World...";
    });
}

if (settingsBtn) {
    settingsBtn.addEventListener("click", function() {
        console.log("[PRIMO Menu] Settings Button Clicked!");
        if (statusBanner) statusBanner.textContent = "Opening Settings Panel...";
    });
}

if (quitBtn) {
    quitBtn.addEventListener("click", function() {
        console.log("[PRIMO Menu] Quit Button Clicked!");
        if (statusBanner) statusBanner.textContent = "Exiting Application...";
    });
}

if (twitterBtn) {
    twitterBtn.addEventListener("click", function() {
        if (statusBanner) statusBanner.textContent = "Connecting to Twitter / X...";
    });
}

if (instagramBtn) {
    instagramBtn.addEventListener("click", function() {
        if (statusBanner) statusBanner.textContent = "Opening Instagram Profile...";
    });
}

if (discordBtn) {
    discordBtn.addEventListener("click", function() {
        if (statusBanner) statusBanner.textContent = "Joining Discord Community...";
    });
}