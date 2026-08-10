# Unity C# <-> JS Bridge Guide

## C# Method Registration
```csharp
context.Register("Game.start", StartGame);
context.Register("Player.getProfile", async () => await GetPlayerProfileAsync());
```

## JavaScript Invocation
```javascript
Unity.Game.start();
const profile = await Unity.Player.getProfile();
```

## Events & Callbacks
```javascript
Unity.on("player:updated", (data) => {
    updateUI(data);
});
```
```csharp
page.Emit("player:updated", newPlayerData);
```
