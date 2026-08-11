using System;
using System.Collections.Generic;
using Jint;
using Jint.Native;
using UnityEngine;

namespace WebUIBridge.Runtime.WebAPIs
{
    public class GeolocationJSProxy
    {
        private readonly Engine _engine;
        private static int _nextWatchId = 1;
        private static readonly Dictionary<int, Action> _activeWatches = new Dictionary<int, Action>();

        public GeolocationJSProxy(Engine engine)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }

        public void getCurrentPosition(JsValue successCallback, JsValue errorCallback = null, JsValue options = null)
        {
            FetchLocation((lat, lon, alt, acc) =>
            {
                if (successCallback != null && !successCallback.IsUndefined() && !successCallback.IsNull())
                {
                    var posObj = CreatePositionObject(lat, lon, alt, acc);
                    _engine.Call(successCallback, posObj);
                }
            }, err =>
            {
                if (errorCallback != null && !errorCallback.IsUndefined() && !errorCallback.IsNull())
                {
                    var errObj = CreateErrorObject(err);
                    _engine.Call(errorCallback, errObj);
                }
            });
        }

        public int watchPosition(JsValue successCallback, JsValue errorCallback = null, JsValue options = null)
        {
            int watchId = _nextWatchId++;
            Action pollAction = () =>
            {
                getCurrentPosition(successCallback, errorCallback, options);
            };

            _activeWatches[watchId] = pollAction;
            pollAction();
            return watchId;
        }

        public void clearWatch(int watchId)
        {
            _activeWatches.Remove(watchId);
        }

        private void FetchLocation(Action<double, double, double, double> onSuccess, Action<string> onError)
        {
            if (Input.location.isEnabledByUser)
            {
                if (Input.location.status == LocationServiceStatus.Stopped)
                {
                    Input.location.Start();
                }

                if (Input.location.status == LocationServiceStatus.Running)
                {
                    var data = Input.location.lastData;
                    onSuccess?.Invoke(data.latitude, data.longitude, data.altitude, data.horizontalAccuracy);
                    return;
                }
            }

            // Fallback Location Mock (e.g. San Francisco coordinates for Editor / Testing)
            double mockLat = 37.7749;
            double mockLon = -122.4194;
            double mockAlt = 15.0;
            double mockAcc = 5.0;

            onSuccess?.Invoke(mockLat, mockLon, mockAlt, mockAcc);
        }

        private JsValue CreatePositionObject(double lat, double lon, double alt, double acc)
        {
            var coordsDict = new Dictionary<string, object>
            {
                ["latitude"] = lat,
                ["longitude"] = lon,
                ["altitude"] = alt,
                ["accuracy"] = acc
            };

            var posDict = new Dictionary<string, object>
            {
                ["coords"] = coordsDict,
                ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            return JsValue.FromObject(_engine, posDict);
        }

        private JsValue CreateErrorObject(string message)
        {
            var errDict = new Dictionary<string, object>
            {
                ["code"] = 1,
                ["message"] = message ?? "Location error"
            };

            return JsValue.FromObject(_engine, errDict);
        }
    }
}
