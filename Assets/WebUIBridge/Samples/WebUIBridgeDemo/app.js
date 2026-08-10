console.log("[WebUI Bridge Demo App] Loaded successfully.");

function switchView(viewName) {
    var title = document.getElementById("view-title");
    var desc = document.getElementById("view-desc");
    if (title && desc) {
        title.textContent = "Active View: " + viewName;
        desc.textContent = "Demonstrating " + viewName + " rendered via HTML/CSS/JS in Unity UI Toolkit.";
    }
}
