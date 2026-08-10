console.log("[Tab Bar Showcase] Engine Initialized...");

var bgColorsBody = ["#ffb457", "#ff96bd", "#9999fb", "#ffe797", "#cffff1"];
var itemColors = ["#ff8c00", "#f54888", "#4343f5", "#e0b115", "#65ddb7"];

var stage = document.querySelector(".stage");
var menu = document.getElementById("tabMenu");
var menuBorder = document.getElementById("menuBorder");
var menuItems = document.querySelectorAll(".menu__item");

function selectTab(index) {
    if (!menuItems || index < 0 || index >= menuItems.length) return;

    for (var i = 0; i < menuItems.length; i++) {
        var item = menuItems[i];
        if (item) {
            item.classList.remove("active");
            var circle = item.querySelector(".item-circle");
            if (circle) {
                circle.style.backgroundColor = "transparent";
            }
        }
    }

    var targetItem = menuItems[index];
    if (targetItem) {
        targetItem.classList.add("active");
        var activeCircle = targetItem.querySelector(".item-circle");
        if (activeCircle) {
            activeCircle.style.backgroundColor = itemColors[index];
        }
    }

    if (stage) {
        stage.style.backgroundColor = bgColorsBody[index];
    }

    if (menuBorder) {
        var offsetLeft = 26 + index * 98;
        menuBorder.style.left = offsetLeft + "px";
    }
}

if (menuItems) {
    for (var i = 0; i < menuItems.length; i++) {
        (function(idx) {
            var btn = menuItems[idx];
            if (btn) {
                btn.addEventListener("click", function() {
                    selectTab(idx);
                });
            }
        })(i);
    }
}

// Select initial tab
selectTab(0);