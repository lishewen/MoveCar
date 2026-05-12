namespace MoveCar.Api.Controllers;

/// <summary>
/// Embedded HTML templates for the MoveCar pages.
/// </summary>
public static class HtmlTemplates
{
    public static string GetIndexPage(string userKey, string carTitle, string baseDomain)
    {
        return $@"<!DOCTYPE html>
<html lang=""zh-CN"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>挪车通知</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; }}
        body {{ font-family: -apple-system, BlinkMacSystemFont, ""Segoe UI"", Roboto, sans-serif; background: #f5f5f5; min-height: 100vh; display: flex; flex-direction: column; align-items: center; padding: 40px 20px; }}
        .container {{ max-width: 480px; width: 100%; text-align: center; }}
        .icon {{ font-size: 80px; margin-bottom: 20px; }}
        h1 {{ font-size: 24px; color: #333; margin-bottom: 8px; }}
        .subtitle {{ color: #666; font-size: 14px; margin-bottom: 30px; }}
        .card {{ background: #fff; border-radius: 16px; padding: 24px; margin-bottom: 20px; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }}
        .status {{ display: inline-block; padding: 6px 16px; border-radius: 20px; font-size: 14px; margin-bottom: 16px; }}
        .status.waiting {{ background: #fff3e0; color: #f57c00; }}
        .status.confirmed {{ background: #e8f5e9; color: #388e3c; }}
        textarea {{ width: 100%; height: 100px; border: 1px solid #e0e0e0; border-radius: 12px; padding: 12px; font-size: 15px; resize: none; margin-bottom: 16px; outline: none; }}
        textarea:focus {{ border-color: #4caf50; }}
        .btn {{ display: block; width: 100%; padding: 14px; border: none; border-radius: 12px; font-size: 16px; font-weight: 600; cursor: pointer; transition: all 0.2s; }}
        .btn-primary {{ background: #4caf50; color: #fff; }}
        .btn-primary:active {{ background: #388e3c; transform: scale(0.98); }}
        .btn-disabled {{ background: #ccc; color: #fff; pointer-events: none; }}
        .location-btn {{ background: #2196f3; color: #fff; margin-bottom: 16px; font-size: 14px; padding: 10px; }}
        .location-btn:active {{ background: #1976d2; }}
        .location-info {{ font-size: 13px; color: #666; margin-bottom: 12px; }}
        .toast {{ position: fixed; top: 20px; left: 50%; transform: translateX(-50%); background: rgba(0,0,0,0.8); color: #fff; padding: 12px 24px; border-radius: 8px; font-size: 14px; z-index: 1000; display: none; }}
        .spinner {{ display: inline-block; width: 20px; height: 20px; border: 2px solid #fff; border-top-color: transparent; border-radius: 50%; animation: spin 0.8s linear infinite; margin-right: 8px; vertical-align: middle; }}
        @keyframes spin {{ to {{ transform: rotate(360deg); }} }}
    </style>
</head>
<body>
    <div class=""toast"" id=""toast""></div>
    <div class=""container"">
        <div class=""icon"">🚗</div>
        <h1>需要挪车</h1>
        <p class=""subtitle"">请通知{carTitle}前来挪车</p>

        <div class=""card"">
            <div id=""statusBar"" class=""status waiting"">等待通知车主...</div>
            <textarea id=""message"" placeholder=""请输入留言，例如：车旁有人等待，请快点来挪车...""></textarea>
            <button class=""btn btn-primary"" id=""sendBtn"" onclick=""sendNotify()"">📢 通知车主挪车</button>
        </div>

        <div class=""card"">
            <button class=""btn location-btn"" onclick=""getLocation()"">📍 发送我的位置</button>
            <div class=""location-info"" id=""locationInfo""></div>
        </div>
    </div>

    <script>
        var userKey = '{userKey}';
        var sessionId = Date.now().toString(36) + Math.random().toString(36).substr(2, 5);
        var pollTimer = null;

        function showToast(msg) {{
            var t = document.getElementById('toast');
            t.textContent = msg;
            t.style.display = 'block';
            setTimeout(function() {{ t.style.display = 'none'; }}, 2000);
        }}

        function sendNotify() {{
            var btn = document.getElementById('sendBtn');
            btn.innerHTML = '<span class=""spinner""></span>发送中...';
            btn.classList.remove('btn-primary');
            btn.classList.add('btn-disabled');

            var body = {{ sessionId: sessionId, message: document.getElementById('message').value || '车旁有人等待' }};
            if (window._location) {{
                body.location = window._location;
            }}

            fetch('/api/notify?u=' + userKey, {{
                method: 'POST',
                headers: {{ 'Content-Type': 'application/json' }},
                body: JSON.stringify(body)
            }})
            .then(function(r) {{ return r.json(); }})
            .then(function(data) {{
                if (data.success) {{
                    showToast('✅ 已通知车主，请耐心等待');
                    document.getElementById('statusBar').textContent = '已通知车主，等待处理...';
                    document.getElementById('statusBar').className = 'status confirmed';
                    startPoll();
                }} else {{
                    showToast('❌ ' + (data.error || '发送失败'));
                    btn.innerHTML = '📢 通知车主挪车';
                    btn.classList.remove('btn-disabled');
                    btn.classList.add('btn-primary');
                }}
            }})
            .catch(function(e) {{
                showToast('❌ 网络错误');
                btn.innerHTML = '📢 通知车主挪车';
                btn.classList.remove('btn-disabled');
                btn.classList.add('btn-primary');
            }});
        }}

        function getLocation() {{
            if (!navigator.geolocation) {{
                showToast('您的浏览器不支持定位');
                return;
            }}
            document.getElementById('locationInfo').textContent = '正在获取位置...';
            navigator.geolocation.getCurrentPosition(function(pos) {{
                window._location = {{ lat: pos.coords.latitude, lng: pos.coords.longitude }};
                document.getElementById('locationInfo').textContent = '✅ 位置已就绪';
            }}, function(err) {{
                document.getElementById('locationInfo').textContent = '❌ 获取位置失败：' + err.message;
            }});
        }}

        function startPoll() {{
            if (pollTimer) return;
            pollTimer = setInterval(function() {{
                fetch('/api/check-status?u=' + userKey + '&s=' + sessionId)
                .then(function(r) {{ return r.json(); }})
                .then(function(data) {{
                    if (data.status === 'confirmed') {{
                        clearInterval(pollTimer);
                        pollTimer = null;
                        document.getElementById('statusBar').textContent = '✅ 车主已确认！';
                        document.getElementById('statusBar').className = 'status confirmed';
                        if (data.ownerLocation && data.ownerLocation.appleUrl) {{
                            document.getElementById('locationInfo').innerHTML = '车主位置：<a href=""' + data.ownerLocation.appleUrl + '"">查看</a>';
                        }}
                    }}
                }});
            }}, 3000);
        }}
    </script>
</body>
</html>";
    }

    public static string GetQrPage(string userKey, string carTitle, string targetUrl)
    {
        return $@"<!DOCTYPE html>
<html lang=""zh-CN"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>生成挪车二维码</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; }}
        body {{ font-family: -apple-system, BlinkMacSystemFont, ""Segoe UI"", Roboto, sans-serif; background: #f5f5f5; min-height: 100vh; display: flex; flex-direction: column; align-items: center; padding: 40px 20px; }}
        .container {{ max-width: 480px; width: 100%; text-align: center; }}
        h1 {{ font-size: 24px; color: #333; margin-bottom: 8px; }}
        .subtitle {{ color: #666; font-size: 14px; margin-bottom: 30px; }}
        .card {{ background: #fff; border-radius: 16px; padding: 24px; margin-bottom: 20px; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }}
        #qrcode {{ margin: 20px auto; }}
        .tip {{ font-size: 13px; color: #999; margin-top: 16px; line-height: 1.6; }}
        .print-btn {{ display: inline-block; padding: 12px 32px; background: #4caf50; color: #fff; border: none; border-radius: 12px; font-size: 15px; cursor: pointer; }}
        .print-btn:active {{ background: #388e3c; }}
    </style>
    <script src=""https://cdn.jsdelivr.net/npm/qrcodejs@1.0.0/qrcode.min.js""></script>
</head>
<body>
    <div class=""container"">
        <h1>🚗 挪车二维码</h1>
        <p class=""subtitle"">{carTitle}的挪车码</p>
        <div class=""card"">
            <div id=""qrcode""></div>
            <p class=""tip"">将此二维码打印后贴在车窗上<br>他人扫码即可通知您挪车</p>
        </div>
        <button class=""print-btn"" onclick=""window.print()"">🖨️ 打印二维码</button>
    </div>
    <script>
        new QRCode(document.getElementById('qrcode'), {{
            text: '{targetUrl}',
            width: 200,
            height: 200
        }});
    </script>
</body>
</html>";
    }

    public static string GetOwnerConfirmPage(string userKey, string carTitle, string baseDomain)
    {
        return $@"<!DOCTYPE html>
<html lang=""zh-CN"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>确认挪车</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; }}
        body {{ font-family: -apple-system, BlinkMacSystemFont, ""Segoe UI"", Roboto, sans-serif; background: #f5f5f5; min-height: 100vh; display: flex; flex-direction: column; align-items: center; padding: 40px 20px; }}
        .container {{ max-width: 480px; width: 100%; text-align: center; }}
        .icon {{ font-size: 80px; margin-bottom: 20px; }}
        h1 {{ font-size: 24px; color: #333; margin-bottom: 8px; }}
        .subtitle {{ color: #666; font-size: 14px; margin-bottom: 30px; }}
        .card {{ background: #fff; border-radius: 16px; padding: 24px; margin-bottom: 20px; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }}
        .info-row {{ display: flex; justify-content: space-between; padding: 12px 0; border-bottom: 1px solid #f0f0f0; }}
        .info-row:last-child {{ border-bottom: none; }}
        .info-label {{ color: #999; font-size: 14px; }}
        .info-value {{ color: #333; font-size: 14px; }}
        .btn {{ display: block; width: 100%; padding: 14px; border: none; border-radius: 12px; font-size: 16px; font-weight: 600; cursor: pointer; transition: all 0.2s; margin-top: 16px; }}
        .btn-confirm {{ background: #4caf50; color: #fff; }}
        .btn-confirm:active {{ background: #388e3c; transform: scale(0.98); }}
        .btn-location {{ background: #2196f3; color: #fff; font-size: 14px; padding: 10px; }}
        .btn-location:active {{ background: #1976d2; }}
        .success {{ background: #e8f5e9; color: #388e3c; padding: 20px; border-radius: 16px; }}
        .success .icon {{ font-size: 60px; }}
        .toast {{ position: fixed; top: 20px; left: 50%; transform: translateX(-50%); background: rgba(0,0,0,0.8); color: #fff; padding: 12px 24px; border-radius: 8px; font-size: 14px; z-index: 1000; display: none; }}
    </style>
</head>
<body>
    <div class=""toast"" id=""toast""></div>
    <div class=""container"">
        <div id=""mainContent"">
            <div class=""icon"">🔔</div>
            <h1>有人需要挪车</h1>
            <p class=""subtitle"">{carTitle}，请确认已收到通知</p>

            <div class=""card"" id=""locationCard"">
                <p style=""color:#666;margin-bottom:12px;"">扫码者位置：</p>
                <div id=""scannerLocation"">正在获取...</div>
            </div>

            <button class=""btn btn-location"" onclick=""getMyLocation()"">📍 发送我的位置给扫码者</button>
            <button class=""btn btn-confirm"" onclick=""confirmMove()"">✅ 我已收到，马上来处理</button>
        </div>
    </div>

    <script>
        var userKey = '{userKey}';

        function showToast(msg) {{
            var t = document.getElementById('toast');
            t.textContent = msg;
            t.style.display = 'block';
            setTimeout(function() {{ t.style.display = 'none'; }}, 2000);
        }}

        // Get scanner's location
        fetch('/api/get-location?u=' + userKey)
            .then(function(r) {{ return r.json(); }})
            .then(function(data) {{
                var el = document.getElementById('scannerLocation');
                if (data.amapUrl) {{
                    el.innerHTML = '<a href=""' + data.amapUrl + '"" style=""color:#2196f3;"">📍 查看扫码者位置（高德地图）</a>' +
                        '<br><a href=""' + data.appleUrl + '"" style=""color:#2196f3;"">📍 查看扫码者位置（苹果地图）</a>';
                }} else {{
                    el.textContent = '暂无位置信息';
                }}
            }})
            .catch(function() {{
                document.getElementById('scannerLocation').textContent = '获取位置失败';
            }});

        function getMyLocation() {{
            if (!navigator.geolocation) {{
                showToast('您的浏览器不支持定位');
                return;
            }}
            navigator.geolocation.getCurrentPosition(function(pos) {{
                fetch('/api/owner-confirm?u=' + userKey, {{
                    method: 'POST',
                    headers: {{ 'Content-Type': 'application/json' }},
                    body: JSON.stringify({{ location: {{ lat: pos.coords.latitude, lng: pos.coords.longitude }} }})
                }})
                .then(function(r) {{ return r.json(); }})
                .then(function(data) {{
                    if (data.success) {{
                        showToast('✅ 已发送您的位置');
                    }}
                }});
            }}, function(err) {{
                showToast('❌ 获取位置失败：' + err.message);
            }});
        }}

        function confirmMove() {{
            fetch('/api/owner-confirm?u=' + userKey, {{
                method: 'POST',
                headers: {{ 'Content-Type': 'application/json' }},
                body: JSON.stringify({{}})
            }})
            .then(function(r) {{ return r.json(); }})
            .then(function(data) {{
                if (data.success) {{
                    document.getElementById('mainContent').innerHTML =
                        '<div class=""success"">' +
                        '<div class=""icon"">✅</div>' +
                        '<h1>已确认</h1>' +
                        '<p style=""color:#666;margin-top:12px;"">扫码者已收到您的确认</p>' +
                        '</div>';
                }}
            }});
        }}
    </script>
</body>
</html>";
    }
}
