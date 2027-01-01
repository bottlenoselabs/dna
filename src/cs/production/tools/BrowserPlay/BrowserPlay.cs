#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

const int PlaySeconds = 3;
const int MostSecondsUntilDrawn = 30;
const int FewestColors = 3;
const int MostSecondsHeld = 10;
const int MillisecondsBetweenImages = 500;
const string HoldOption = "--hold";
const string GamepadStart = "Gamepad";
const string SafariEnter = "\uE007";
const string SafariDriver = "safaridriver";
const int MostSecondsForAnAnswer = 40;
const int MostSecondsForChromeToStart = 30;
const int MostChromeStarts = 2;
const int MillisecondsBetweenLooks = 50;
const int MostSecondsForSafariToQuit = 5;
const string StartedSafari = "Safari.app/Contents/MacOS/Safari .*--automation";

if (args.Length < 3)
{
    Console.Error.WriteLine("Usage: dotnet BrowserPlay.cs <Chrome's executable, or safaridriver> <published game's folder> <image.png> [--hold <keys, one after the other, such as Enter,KeyD, or a gamepad's button by its number in a browser, such as Gamepad0>] [Chrome's options]");
    return 1;
}

var browserPath = args[0];
var isSafari = Path.GetFileName(browserPath) == SafariDriver;
var gameFolder = Path.GetFullPath(args[1]);
var imagePath = Path.GetFullPath(args[2]);
string[] heldKeys = args.Length > 4 && args[3] == HoldOption ? args[4].Split(',') : [];
var chromeOptions = args[(heldKeys.Length == 0 ? 3 : 5)..];
var port = FindFreePort();
var server = new HttpListener();
server.Prefixes.Add($"http://127.0.0.1:{port}/");
server.Start();
new Thread(Serve) { IsBackground = true }.Start();

var profileFolder = Directory.CreateTempSubdirectory("browser-play-").FullName;
var browserLines = new ConcurrentQueue<string>();
var socket = new ClientWebSocket();
var safari = new HttpClient { Timeout = TimeSpan.FromSeconds(MostSecondsForAnAnswer) };
var problems = new List<string>();
var messageId = 0;
string? sessionId = null;
var isPlayed = false;
var browser = isSafari ? StartSafari() : StartChrome();
try
{
    if (isSafari)
    {
        OpenInSafari();
    }
    else
    {
        OpenInChrome();
    }

    isPlayed = Play();
}
catch (InvalidOperationException exception)
{
    problems.Add(exception.Message);
}
catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
{
    problems.Add($"Safari stopped answering, which a click in its window can do too: {exception.Message}");
}

browser.Kill(true);
browser.WaitForExit();
browser.Dispose();
if (isSafari)
{
    QuitSafari();
}

socket.Dispose();
safari.Dispose();
server.Close();
Directory.Delete(profileFolder, true);
if (problems.Count != 0)
{
    foreach (var line in browserLines)
    {
        Console.Error.WriteLine($"Browser: {line}");
    }
}

foreach (var problem in problems)
{
    Console.Error.WriteLine($"error: {problem}");
}

return isPlayed && problems.Count == 0 ? 0 : 1;

void OpenInChrome()
{
    if (socket.State != WebSocketState.Open)
    {
        throw new InvalidOperationException("Chrome didn't start.");
    }

    var target = Call("Target.createTarget", new JsonObject { ["url"] = "about:blank" });
    var attached = Call("Target.attachToTarget", new JsonObject { ["targetId"] = (string)target["targetId"]!, ["flatten"] = true });
    sessionId = (string)attached["sessionId"]!;
    Call("Runtime.enable", []);
    Call("Page.enable", []);
    Call("Page.navigate", new JsonObject { ["url"] = $"http://127.0.0.1:{port}/index.html?v=1" });
}

void OpenInSafari()
{
    if (IsSafariOpen())
    {
        throw new InvalidOperationException("Quit Safari first: it can only be tested when it isn't open.");
    }

    if (browser.HasExited)
    {
        throw new InvalidOperationException("safaridriver didn't start.");
    }

    var options = new JsonObject { ["capabilities"] = new JsonObject() };
    sessionId = (string)CallSafari(HttpMethod.Post, string.Empty, options)!["sessionId"]!;
    CallSafari(HttpMethod.Post, "/url", new JsonObject { ["url"] = $"http://127.0.0.1:{port}/index.html?v=1" });
}

void QuitSafari()
{
    var quit = Process.Start("/usr/bin/pkill", ["-f", StartedSafari]);
    quit.WaitForExit();
    var time = Stopwatch.StartNew();
    while (quit.ExitCode == 0 && IsSafariOpen() && time.Elapsed.TotalSeconds < MostSecondsForSafariToQuit)
    {
        Thread.Sleep(MillisecondsBetweenImages);
    }
}

bool Play()
{
    Thread.Sleep(PlaySeconds * 1000);

    var image = TakeImage();
    for (var second = PlaySeconds; second < MostSecondsUntilDrawn && !IsDrawn(image); second++)
    {
        Thread.Sleep(1000);
        image = TakeImage();
    }

    foreach (var key in heldKeys)
    {
        if (ReadMessage().Length == 0)
        {
            image = Hold(key, image);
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
    var message = ReadMessage();
    Console.WriteLine($"The image has {colorCount} colors, and the page has {frameCount} frames a second.");
    if (message.Length != 0)
    {
        problems.Add($"The page says: {message}");
    }

    if (!IsDrawn(image))
    {
        problems.Add("The game drew nothing.");
    }

    if (isSafari)
    {
        var lines = Evaluate("browserPlayLines");
        foreach (var line in lines.AsArray())
        {
            ReadConsole((string)line!["kind"]!, (string)line["text"]!);
        }
    }

    return true;
}

string ReadMessage()
{
    return (string)Evaluate("document.getElementById('message')?.textContent ?? 'There is no game here.'")!;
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
    if (isSafari)
    {
        return (string)CallSafari(HttpMethod.Get, "/screenshot", null)!;
    }

    return (string)Call("Page.captureScreenshot", new JsonObject { ["format"] = "png" })["data"]!;
}

string Hold(string key, string imageBefore)
{
    var image = imageBefore;
    SendKey(true, key);
    var heldTime = Stopwatch.StartNew();
    while (image == imageBefore && heldTime.Elapsed.TotalSeconds < MostSecondsHeld)
    {
        Thread.Sleep(MillisecondsBetweenImages);
        image = TakeImage();
    }

    if (ReadMessage().Length == 0)
    {
        SendKey(false, key);
    }

    if (image == imageBefore)
    {
        problems.Add($"Holding {key} for {MostSecondsHeld} seconds didn't change the image.");
    }

    return image;
}

void SendKey(bool isDown, string code)
{
    if (code.StartsWith(GamepadStart, StringComparison.Ordinal))
    {
        SendGamepadButton(isDown, code);
        return;
    }

    if (isSafari)
    {
        SendKeyToSafari(isDown, code);
        return;
    }

    var parameters = new JsonObject
    {
        ["type"] = isDown ? "rawKeyDown" : "keyUp",
        ["code"] = code,
        ["key"] = code
    };
    Call("Input.dispatchKeyEvent", parameters);
}

void SendGamepadButton(bool isDown, string code)
{
    if (!int.TryParse(code[GamepadStart.Length..], CultureInfo.InvariantCulture, out var button))
    {
        throw new InvalidOperationException($"BrowserPlay needs a gamepad button's number, such as Gamepad0, not {code}.");
    }

    Evaluate($$"""
        (() => {
          const buttons = Array.from({ length: 17 }, () => ({ pressed: false, value: 0 }))
          buttons[{{button}}] = { pressed: {{(isDown ? "true" : "false")}}, value: {{(isDown ? 1 : 0)}} }
          navigator.getGamepads = () => [{ connected: true, mapping: "standard", axes: [0, 0, 0, 0], buttons }]
          return true
        })()
        """);
}

void SendKeyToSafari(bool isDown, string code)
{
    var isLetter = code.StartsWith("Key", StringComparison.Ordinal);
    if (!isLetter && code != "Enter")
    {
        throw new InvalidOperationException($"BrowserPlay can only hold Enter or a letter in Safari, such as KeyD, not {code}.");
    }

    var action = new JsonObject
    {
        ["type"] = isDown ? "keyDown" : "keyUp",
        ["value"] = isLetter ? code[3..] : SafariEnter
    };
    var keyboard = new JsonObject
    {
        ["type"] = "key",
        ["id"] = "keyboard",
        ["actions"] = new JsonArray(action)
    };
    CallSafari(HttpMethod.Post, "/actions", new JsonObject { ["actions"] = new JsonArray(keyboard) });
}

JsonNode Evaluate(string script)
{
    if (isSafari)
    {
        var options = new JsonObject
        {
            ["script"] = $"return Promise.resolve({script})",
            ["args"] = new JsonArray()
        };
        return CallSafari(HttpMethod.Post, "/execute/sync", options)!;
    }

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

JsonNode? CallSafari(
    HttpMethod method,
    string path,
    JsonObject? parameters)
{
    var sessionPath = sessionId == null ? "session" : $"session/{sessionId}";
    using var request = new HttpRequestMessage(method, sessionPath + path);
    if (parameters != null)
    {
        request.Content = new StringContent(parameters.ToJsonString(), Encoding.UTF8, "application/json");
    }

    using var response = safari.Send(request);
    var value = JsonNode.Parse(response.Content.ReadAsStream())!["value"];
    return response.IsSuccessStatusCode ? value : throw new InvalidOperationException($"Safari: {value!["message"]}");
}

JsonNode Receive()
{
    var bytes = new MemoryStream();
    var buffer = new byte[65536];
    while (true)
    {
        var receiving = socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        if (!receiving.Wait(TimeSpan.FromSeconds(MostSecondsForAnAnswer)))
        {
            throw new InvalidOperationException($"Chrome didn't answer in {MostSecondsForAnAnswer} seconds.");
        }

        var received = receiving.Result;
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
        ReadConsole(kind, text);
    }
}

void ReadConsole(string kind, string text)
{
    Console.WriteLine($"{kind}: {text}");
    if (kind is "error" or "warning")
    {
        problems.Add($"The game wrote to the console: {text}");
    }
}

Process StartSafari()
{
    var driverPort = FindFreePort();
    safari.BaseAddress = new Uri($"http://127.0.0.1:{driverPort}/");
    var process = Process.Start(browserPath, ["--port", $"{driverPort}"]);
    var time = Stopwatch.StartNew();
    while (!process.HasExited && !IsListening(driverPort) && time.Elapsed.TotalSeconds < MostSecondsUntilDrawn)
    {
        Thread.Sleep(MillisecondsBetweenImages);
    }

    return process;
}

Process StartChrome()
{
    var process = StartChromeOnce(1, out var address);
    for (var start = 2; address == null && start <= MostChromeStarts; start++)
    {
        Console.WriteLine($"Chrome didn't start in {MostSecondsForChromeToStart} seconds or it stopped, so it's started again.");
        process.Kill(true);
        process.WaitForExit();
        process.Dispose();
        process = StartChromeOnce(start, out address);
    }

    if (address != null)
    {
        socket.ConnectAsync(new Uri(address), CancellationToken.None).Wait(TimeSpan.FromSeconds(MostSecondsForAnAnswer));
    }

    return process;
}

Process StartChromeOnce(int start, out string? address)
{
    var startInfo = new ProcessStartInfo(browserPath)
    {
        RedirectStandardError = true
    };
    string[] options =
    [
        "--headless=new",
        "--remote-debugging-port=0",
        $"--user-data-dir={Path.Combine(profileFolder, $"{start}")}",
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
    var addresses = new ConcurrentQueue<string>();
    new Thread(() => KeepLines(process.StandardError, addresses)) { IsBackground = true }.Start();
    var time = Stopwatch.StartNew();
    while (!addresses.TryDequeue(out address) && !process.HasExited && time.Elapsed.TotalSeconds < MostSecondsForChromeToStart)
    {
        Thread.Sleep(MillisecondsBetweenLooks);
    }

    return process;
}

void KeepLines(StreamReader reader, ConcurrentQueue<string> addresses)
{
    const string AddressStart = "DevTools listening on ";
    while (reader.ReadLine() is { } line)
    {
        if (line.StartsWith(AddressStart, StringComparison.Ordinal))
        {
            addresses.Enqueue(line[AddressStart.Length..]);
        }
        else
        {
            browserLines.Enqueue(line);
        }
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
            if (isSafari && Path.GetExtension(path) == ".html")
            {
                response.OutputStream.Write(Encoding.UTF8.GetBytes(AddConsoleReader(File.ReadAllText(path))));
            }
            else
            {
                response.OutputStream.Write(File.ReadAllBytes(path));
            }
        }
        else
        {
            response.StatusCode = 404;
        }

        response.Close();
    }
}

static string AddConsoleReader(string page)
{
    return page.Replace("<head>", """
        <head>
        <script>
        globalThis.browserPlayLines = []
        for (const [name, kind] of [["log", "log"], ["warn", "warning"], ["error", "error"]]) {
          const write = console[name]
          console[name] = (...parts) => {
            browserPlayLines.push({ kind, text: parts.map(part => part?.stack ? `${part}\n${part.stack}` : part).join(" ") })
            write.apply(console, parts)
          }
        }
        addEventListener("error", event => browserPlayLines.push({ kind: "error", text: event.message }))
        addEventListener("unhandledrejection", event => browserPlayLines.push({ kind: "error", text: `${event.reason}` }))
        </script>
        """, StringComparison.Ordinal);
}

static bool IsSafariOpen()
{
    return Process.GetProcessesByName("Safari").Length != 0;
}

static bool IsListening(int port)
{
    var client = new TcpClient();
    try
    {
        client.Connect(IPAddress.Loopback, port);
        return true;
    }
    catch (SocketException)
    {
        return false;
    }
    finally
    {
        client.Dispose();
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
