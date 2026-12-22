#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;

const int PlaySeconds = 3;
const int MostSecondsUntilDrawn = 30;
const int FewestColors = 3;
const int MostSecondsHeld = 10;
const int MillisecondsBetweenImages = 500;
const string HoldOption = "--hold";

if (args.Length < 3)
{
    Console.Error.WriteLine("Usage: dotnet BrowserPlay.cs <Chrome's executable> <published game's folder> <image.png> [--hold <key, such as ArrowRight>] [Chrome's options]");
    return 1;
}

var chromePath = args[0];
var gameFolder = Path.GetFullPath(args[1]);
var imagePath = Path.GetFullPath(args[2]);
var heldKey = args.Length > 4 && args[3] == HoldOption ? args[4] : null;
var chromeOptions = args[(heldKey == null ? 3 : 5)..];
var port = FindFreePort();
var server = new HttpListener();
server.Prefixes.Add($"http://127.0.0.1:{port}/");
server.Start();
new Thread(Serve) { IsBackground = true }.Start();

var profileFolder = Directory.CreateTempSubdirectory("browser-play-").FullName;
var chromeLines = new ConcurrentQueue<string>();
var chrome = StartChrome(out var address);
var socket = new ClientWebSocket();
var problems = new List<string>();
var messageId = 0;
string? sessionId = null;
var isPlayed = false;
if (address == null)
{
    problems.Add("Chrome didn't start.");
}
else
{
    socket.ConnectAsync(new Uri(address), CancellationToken.None).Wait();
    isPlayed = Play();
}

chrome.Kill(true);
chrome.WaitForExit();
chrome.Dispose();
socket.Dispose();
server.Close();
Directory.Delete(profileFolder, true);
if (problems.Count != 0)
{
    foreach (var line in chromeLines)
    {
        Console.Error.WriteLine($"Chrome: {line}");
    }
}

foreach (var problem in problems)
{
    Console.Error.WriteLine($"error: {problem}");
}

return isPlayed && problems.Count == 0 ? 0 : 1;

bool Play()
{
    var target = Call("Target.createTarget", new JsonObject { ["url"] = "about:blank" });
    var attached = Call("Target.attachToTarget", new JsonObject { ["targetId"] = (string)target["targetId"]!, ["flatten"] = true });
    sessionId = (string)attached["sessionId"]!;
    Call("Runtime.enable", []);
    Call("Page.enable", []);
    Call("Page.navigate", new JsonObject { ["url"] = $"http://127.0.0.1:{port}/index.html" });
    Thread.Sleep(PlaySeconds * 1000);

    var image = TakeImage();
    for (var second = PlaySeconds; second < MostSecondsUntilDrawn && !IsDrawn(image); second++)
    {
        Thread.Sleep(1000);
        image = TakeImage();
    }

    if (heldKey != null)
    {
        var imageBefore = image;
        SendKey("rawKeyDown", heldKey);
        var heldTime = Stopwatch.StartNew();
        while (image == imageBefore && heldTime.Elapsed.TotalSeconds < MostSecondsHeld)
        {
            Thread.Sleep(MillisecondsBetweenImages);
            image = TakeImage();
        }

        SendKey("keyUp", heldKey);
        if (image == imageBefore)
        {
            problems.Add($"Holding {heldKey} for {MostSecondsHeld} seconds didn't change the image.");
        }
    }

    File.WriteAllBytes(imagePath, Convert.FromBase64String(image));
    var frameCount = (int)Evaluate("""
        new Promise(resolve => {
          let count = 0
          const start = performance.now()
          const countFrame = () => performance.now() - start < 1000 ? (count++, requestAnimationFrame(countFrame)) : resolve(count)
          countFrame()
        })
        """);
    var colorCount = CountColors(image);
    var message = (string)Evaluate("document.getElementById('message')?.textContent ?? 'There is no game here.'")!;
    Console.WriteLine($"The image has {colorCount} colors, and the page has {frameCount} frames a second.");
    if (message.Length != 0)
    {
        problems.Add($"The page says: {message}");
    }

    if (!IsDrawn(image))
    {
        problems.Add("The game drew nothing.");
    }

    return true;
}

bool IsDrawn(string image)
{
    var isLoading = (bool)Evaluate("document.getElementById('loading') !== null")!;
    return !isLoading && CountColors(image) >= FewestColors;
}

int CountColors(string image)
{
    return (int)Evaluate($$"""
        (async () => {
          const response = await fetch("data:image/png;base64,{{image}}")
          const image = await createImageBitmap(await response.blob())
          const context = new OffscreenCanvas(image.width, image.height).getContext("2d")
          context.drawImage(image, 0, 0)
          return new Set(new Uint32Array(context.getImageData(0, 0, image.width, image.height).data.buffer)).size
        })()
        """);
}

string TakeImage()
{
    return (string)Call("Page.captureScreenshot", new JsonObject { ["format"] = "png" })["data"]!;
}

void SendKey(string type, string code)
{
    var parameters = new JsonObject
    {
        ["type"] = type,
        ["code"] = code,
        ["key"] = code
    };
    Call("Input.dispatchKeyEvent", parameters);
}

JsonNode Evaluate(string script)
{
    var parameters = new JsonObject
    {
        ["expression"] = script,
        ["awaitPromise"] = true,
        ["returnByValue"] = true
    };
    return Call("Runtime.evaluate", parameters)["result"]!["value"]!;
}

JsonNode Call(string method, JsonObject parameters)
{
    var id = ++messageId;
    var request = new JsonObject
    {
        ["id"] = id,
        ["method"] = method,
        ["params"] = parameters
    };
    if (sessionId != null)
    {
        request["sessionId"] = sessionId;
    }

    socket.SendAsync(Encoding.UTF8.GetBytes(request.ToJsonString()), WebSocketMessageType.Text, true, CancellationToken.None).Wait();
    while (true)
    {
        var message = Receive();
        if ((int?)message["id"] == id)
        {
            return message["result"] ?? throw new InvalidOperationException($"{method}: {message["error"]}");
        }

        ReadEvent(message);
    }
}

JsonNode Receive()
{
    var bytes = new MemoryStream();
    var buffer = new byte[65536];
    while (true)
    {
        var received = socket.ReceiveAsync(buffer, CancellationToken.None).Result;
        bytes.Write(buffer, 0, received.Count);
        if (received.EndOfMessage)
        {
            return JsonNode.Parse(bytes.ToArray())!;
        }
    }
}

void ReadEvent(JsonNode message)
{
    var parameters = message["params"];
    if ((string?)message["method"] == "Runtime.exceptionThrown")
    {
        problems.Add($"The page threw an exception: {parameters!["exceptionDetails"]!.ToJsonString()}");
    }
    else if ((string?)message["method"] == "Runtime.consoleAPICalled")
    {
        var kind = (string)parameters!["type"]!;
        var text = string.Join(' ', parameters["args"]!.AsArray().Select(argument => (argument!["value"] ?? argument["description"])?.ToString()));
        Console.WriteLine($"{kind}: {text}");
        if (kind is "error" or "warning")
        {
            problems.Add($"The game wrote to the console: {text}");
        }
    }
}

Process StartChrome(out string? address)
{
    var startInfo = new ProcessStartInfo(chromePath)
    {
        RedirectStandardError = true
    };
    string[] options =
    [
        "--headless=new",
        "--remote-debugging-port=0",
        $"--user-data-dir={profileFolder}",
        "--no-first-run",
        "--window-size=800,800",
        .. chromeOptions,
        "about:blank"
    ];
    foreach (var option in options)
    {
        startInfo.ArgumentList.Add(option);
    }

    var process = Process.Start(startInfo)!;
    const string AddressStart = "DevTools listening on ";
    var line = process.StandardError.ReadLine();
    while (line != null && !line.StartsWith(AddressStart, StringComparison.Ordinal))
    {
        chromeLines.Enqueue(line);
        line = process.StandardError.ReadLine();
    }

    address = line?[AddressStart.Length..];
    new Thread(() => KeepLines(process.StandardError)) { IsBackground = true }.Start();
    return process;
}

void KeepLines(StreamReader reader)
{
    while (reader.ReadLine() is { } line)
    {
        chromeLines.Enqueue(line);
    }
}

void Serve()
{
    while (true)
    {
        HttpListenerContext context;
        try
        {
            context = server.GetContext();
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
        {
            return;
        }

        var response = context.Response;
        var path = Path.GetFullPath(Path.Combine(gameFolder, Uri.UnescapeDataString(context.Request.Url!.AbsolutePath).TrimStart('/')));
        if (path.StartsWith(gameFolder, StringComparison.Ordinal) && File.Exists(path))
        {
            response.ContentType = Path.GetExtension(path) switch
            {
                ".css" => "text/css",
                ".html" => "text/html",
                ".js" => "text/javascript",
                ".wasm" => "application/wasm",
                _ => "application/octet-stream"
            };
            response.OutputStream.Write(File.ReadAllBytes(path));
        }
        else
        {
            response.StatusCode = 404;
        }

        response.Close();
    }
}

static int FindFreePort()
{
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Dispose();
    return port;
}
