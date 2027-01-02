// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

const argumentsBindingSize = 4096;
const copyRowAlignment = 256;
const textureCount = 15;
const samplerCount = 4;
const depthFormat = "depth32float";
const textureFormats = [undefined, "bgra8unorm-srgb", "rgba8unorm", "rgba8unorm-srgb", "rgba16float", depthFormat];
const multisampledSampleCount = 4;
const canvasFormat = "bgra8unorm";
const canvasViewFormat = "bgra8unorm-srgb";
const compares = ["always", "less", "less-equal", "equal", "greater", "greater-equal"];
const alphaBlend = {
  color: { srcFactor: "src-alpha", dstFactor: "one-minus-src-alpha" },
  alpha: { srcFactor: "one", dstFactor: "one-minus-src-alpha" },
};
const addBlend = {
  color: { srcFactor: "src-alpha", dstFactor: "one" },
  alpha: { srcFactor: "one", dstFactor: "one" },
};
const premultipliedBlend = {
  color: { srcFactor: "one", dstFactor: "one-minus-src-alpha" },
  alpha: { srcFactor: "one", dstFactor: "one-minus-src-alpha" },
};
const blends = [undefined, alphaBlend, addBlend, premultipliedBlend];
const culls = ["none", "back"];
const filters = ["nearest", "linear"];
const wraps = ["clamp-to-edge", "repeat", "mirror-repeat"];
const inputTypes = { keyDown: 1, keyRepeat: 2, keyUp: 3, mouseDown: 4, mouseUp: 5, mouseMove: 6, mouseWheel: 7, releaseKeysAndMouseButtons: 8 };
const wheelUnitsPerNotch = [100, 3, 1];
const gamepadSize = 32;
const leftTrigger = 6;
const rightTrigger = 7;
const createOption = 1;
const success = 0;
const badDescriptor = 8;
const missing = 44;
const notSupported = 52;
const noSpace = 51;
const readOnly = 69;
const gameFolder = 3;
const playerData = "player-data:/";

let memory;

const view = () => new DataView(memory.buffer);
const bytesAt = (address, length) => new Uint8Array(memory.buffer, address, length);
const textAt = (address, length) => new TextDecoder().decode(bytesAt(address, length).slice());

class Exit {
  constructor(code) {
    this.code = code;
  }
}

function createTable() {
  const items = [null];
  const free = [];
  return {
    add(item) {
      const id = free.pop() ?? items.length;
      items[id] = item;
      return id;
    },
    get: id => items[id],
    remove(id) {
      items[id] = null;
      free.push(id);
    },
  };
}

function readPlayerData(name) {
  try {
    const text = localStorage.getItem(name);
    return text === null ? null : Uint8Array.from(atob(text), character => character.charCodeAt(0));
  } catch {
    return null;
  }
}

function writePlayerData(name, bytes) {
  try {
    localStorage.setItem(name, btoa(Array.from(bytes, byte => String.fromCharCode(byte)).join("")));
    return success;
  } catch {
    return noSpace;
  }
}

function removePlayerData(name) {
  try {
    localStorage.removeItem(name);
    return success;
  } catch {
    return missing;
  }
}

function createSystem(commandLine) {
  const files = new Map([[gameFolder, {}]]);
  let nextFile = gameFolder + 1;
  let line = "";
  const decoder = new TextDecoder();
  const encoded = commandLine.map(argument => new TextEncoder().encode(argument + "\0"));

  const writeLog = text => {
    line += text;
    const lines = line.split("\n");
    line = lines.pop();
    for (const written of lines) {
      const write = /(^| )(fail|crit): /.test(written) ? console.error : / warn: /.test(written) ? console.warn : console.log;
      write(written);
    }
  };

  const openPlayerData = (name, isCreated, result) => {
    const bytes = isCreated ? new Uint8Array() : readPlayerData(name);
    if (!bytes) {
      return missing;
    }
    const error = isCreated ? writePlayerData(name, bytes) : success;
    if (error === success) {
      const file = nextFile++;
      files.set(file, { bytes, position: 0, createdName: isCreated ? name : undefined });
      view().setUint32(result, file, true);
    }
    return error;
  };

  const system = {
    args_sizes_get(count, size) {
      view().setUint32(count, encoded.length, true);
      view().setUint32(size, encoded.reduce((total, argument) => total + argument.length, 0), true);
      return success;
    },
    args_get(pointers, text) {
      for (const argument of encoded) {
        view().setUint32(pointers, text, true);
        bytesAt(text, argument.length).set(argument);
        pointers += 4;
        text += argument.length;
      }
      return success;
    },
    clock_time_get(clock, precision, time) {
      const milliseconds = clock === 0 ? Date.now() : performance.now();
      view().setBigUint64(time, BigInt(Math.round(milliseconds * 1e6)), true);
      return success;
    },
    random_get(address, length) {
      const random = crypto.getRandomValues(new Uint8Array(length));
      bytesAt(address, length).set(random);
      return success;
    },
    fd_prestat_get(file, result) {
      if (file !== gameFolder) {
        return badDescriptor;
      }
      view().setUint32(result, 0, true);
      view().setUint32(result + 4, 1, true);
      return success;
    },
    fd_prestat_dir_name(file, address) {
      bytesAt(address, 1).set([".".charCodeAt(0)]);
      return success;
    },
    fd_fdstat_get(file, result) {
      if (file > 2 && !files.has(file)) {
        return badDescriptor;
      }
      const [characters, folder, regular] = [2, 3, 4];
      bytesAt(result, 24).fill(0);
      view().setUint8(result, file < gameFolder ? characters : file === gameFolder ? folder : regular);
      bytesAt(result + 8, 16).fill(0xff);
      return success;
    },
    async path_open(folder, lookup, path, pathLength, options, rights, inheritedRights, flags, result) {
      const name = textAt(path, pathLength);
      if (name.startsWith(playerData)) {
        return openPlayerData(name, (options & createOption) !== 0, result);
      }
      if (options !== 0) {
        return readOnly;
      }
      const url = name.split("/").map(encodeURIComponent).join("/");
      const response = await fetch(url).catch(() => null);
      if (!response?.ok) {
        return missing;
      }
      const bytes = new Uint8Array(await response.arrayBuffer());
      const file = nextFile++;
      files.set(file, { bytes, position: 0 });
      view().setUint32(result, file, true);
      return success;
    },
    fd_pread(file, parts, partCount, offset, result) {
      const bytes = files.get(file)?.bytes;
      if (!bytes) {
        return badDescriptor;
      }
      let position = Number(offset);
      let total = 0;
      for (let i = 0; i < partCount; i++) {
        const address = view().getUint32(parts + 8 * i, true);
        const length = view().getUint32(parts + 8 * i + 4, true);
        const part = bytes.subarray(position, position + length);
        bytesAt(address, part.length).set(part);
        position += part.length;
        total += part.length;
      }
      view().setUint32(result, total, true);
      return success;
    },
    fd_seek(file, offset, from, result) {
      const opened = files.get(file);
      if (!opened?.bytes) {
        return badDescriptor;
      }
      const start = [0, opened.position, opened.bytes.length][from];
      opened.position = start + Number(offset);
      view().setBigUint64(result, BigInt(opened.position), true);
      return success;
    },
    fd_write(file, parts, partCount, result) {
      const opened = files.get(file);
      if (file !== 1 && file !== 2 && !opened?.createdName) {
        return badDescriptor;
      }
      let total = 0;
      let written = opened?.bytes;
      for (let i = 0; i < partCount; i++) {
        const address = view().getUint32(parts + 8 * i, true);
        const length = view().getUint32(parts + 8 * i + 4, true);
        if (opened) {
          written = new Uint8Array([...written, ...bytesAt(address, length)]);
        } else {
          writeLog(decoder.decode(bytesAt(address, length).slice(), { stream: true }));
        }
        total += length;
      }
      if (opened) {
        const error = writePlayerData(opened.createdName, written);
        if (error !== success) {
          return error;
        }
        opened.bytes = written;
      }
      view().setUint32(result, total, true);
      return success;
    },
    fd_sync: file => files.has(file) ? success : badDescriptor,
    path_create_directory: (folder, path, pathLength) => `${textAt(path, pathLength)}/`.startsWith(playerData) ? success : readOnly,
    path_rename(folder, path, pathLength, newFolder, newPath, newPathLength) {
      const name = textAt(path, pathLength);
      const newName = textAt(newPath, newPathLength);
      if (!name.startsWith(playerData) || !newName.startsWith(playerData)) {
        return readOnly;
      }
      const bytes = readPlayerData(name);
      if (!bytes) {
        return missing;
      }
      removePlayerData(name);
      return writePlayerData(newName, bytes);
    },
    path_unlink_file(folder, path, pathLength) {
      const name = textAt(path, pathLength);
      return name.startsWith(playerData) ? removePlayerData(name) : readOnly;
    },
    fd_close(file) {
      return files.delete(file) ? success : badDescriptor;
    },
    async poll_oneoff(subscriptions, events, count, result) {
      const nanoseconds = view().getBigUint64(subscriptions + 24, true);
      const userData = view().getBigUint64(subscriptions, true);
      await new Promise(resolve => setTimeout(resolve, Number(nanoseconds) / 1e6));
      bytesAt(events, 32).fill(0);
      view().setBigUint64(events, userData, true);
      view().setUint32(result, 1, true);
      return success;
    },
    proc_exit(code) {
      throw new Exit(code);
    },
  };
  system.path_open = new WebAssembly.Suspending(system.path_open);
  system.poll_oneoff = new WebAssembly.Suspending(system.poll_oneoff);
  return new Proxy(system, { get: (functions, name) => functions[name] ?? (() => notSupported) });
}

function canReadGamepads() {
  try {
    navigator.getGamepads();
    return true;
  } catch (error) {
    console.warn(`Gamepads can't be used: ${error.message}`);
    return false;
  }
}

function writeGamepad(address, gamepad) {
  const fields = view();
  const isUsable = gamepad?.connected && gamepad.mapping === "standard";
  fields.setInt32(address, isUsable ? 1 : 0, true);
  if (!isUsable) {
    return;
  }
  const { axes, buttons } = gamepad;
  const held = buttons.reduce((bits, button, index) => button.pressed ? bits | 1 << index : bits, 0);
  fields.setInt32(address + 4, held, true);
  const positions = [axes[0], axes[1], axes[2], axes[3], buttons[leftTrigger]?.value, buttons[rightTrigger]?.value];
  positions.forEach((position, index) => fields.setFloat32(address + 8 + index * 4, position ?? 0, true));
}

function createWindow(canvas) {
  const inputEvents = [];
  let observer;
  let listening;
  let width = 0;
  let height = 0;
  let isSizeChanged = false;
  let hasGamepads = false;

  const setSize = (newWidth, newHeight) => {
    width = newWidth;
    height = newHeight;
    isSizeChanged = true;
  };

  const addKey = (type, event) => inputEvents.push({ type, code: event.code });

  const addMouse = (type, event, deltaX = 0, deltaY = 0) => {
    const rectangle = canvas.getBoundingClientRect();
    const scale = canvas.width / rectangle.width;
    const x = (event.clientX - rectangle.left) * scale;
    const y = (event.clientY - rectangle.top) * scale;
    inputEvents.push({ type, button: event.button, x, y, deltaX, deltaY });
  };

  const listen = () => {
    listening = new AbortController();
    const options = { signal: listening.signal, passive: false };
    canvas.addEventListener("keydown", event => {
      const isMeta = event.key === "Meta";
      if (event.metaKey && !isMeta) {
        return;
      }
      if (!/^F\d+$/.test(event.key)) {
        event.preventDefault();
      }
      addKey(event.repeat ? inputTypes.keyRepeat : inputTypes.keyDown, event);
    }, options);
    canvas.addEventListener("keyup", event => {
      event.preventDefault();
      if (event.key === "Meta") {
        inputEvents.push({ type: inputTypes.releaseKeysAndMouseButtons });
      } else {
        addKey(inputTypes.keyUp, event);
      }
    }, options);
    canvas.addEventListener("blur", () => inputEvents.push({ type: inputTypes.releaseKeysAndMouseButtons }), options);
    canvas.addEventListener("mousedown", event => {
      event.preventDefault();
      canvas.focus();
      addMouse(inputTypes.mouseDown, event);
    }, options);
    canvas.addEventListener("contextmenu", event => event.preventDefault(), options);
    canvas.addEventListener("wheel", event => {
      event.preventDefault();
      const unitsPerNotch = wheelUnitsPerNotch[event.deltaMode];
      addMouse(inputTypes.mouseWheel, event, event.deltaX / unitsPerNotch, -event.deltaY / unitsPerNotch);
    }, options);
    addEventListener("mouseup", event => {
      event.preventDefault();
      addMouse(inputTypes.mouseUp, event);
    }, options);
    addEventListener("mousemove", event => {
      const scale = canvas.width / canvas.getBoundingClientRect().width;
      addMouse(inputTypes.mouseMove, event, event.movementX * scale, event.movementY * scale);
    }, options);
  };

  return {
    openWindow(title, titleLength, styleWidth, styleHeight) {
      document.title = textAt(title, titleLength);
      const isInFrame = window !== parent;
      canvas.style.width = isInFrame ? "100vw" : `${styleWidth}px`;
      canvas.style.height = isInFrame ? "100vh" : `${styleHeight}px`;
      const rectangle = canvas.getBoundingClientRect();
      setSize(Math.round(rectangle.width * devicePixelRatio), Math.round(rectangle.height * devicePixelRatio));
      const hasDevicePixels = "devicePixelContentBoxSize" in ResizeObserverEntry.prototype;
      observer = new ResizeObserver(entries => {
        const size = hasDevicePixels ? entries[0].devicePixelContentBoxSize[0] : entries[0].contentBoxSize[0];
        const scale = hasDevicePixels ? 1 : devicePixelRatio;
        setSize(Math.round(size.inlineSize * scale), Math.round(size.blockSize * scale));
      });
      observer.observe(canvas, { box: hasDevicePixels ? "device-pixel-content-box" : "content-box" });
      listen();
      hasGamepads = canReadGamepads();
      canvas.focus();
    },
    closeWindow() {
      listening.abort();
      observer.disconnect();
      canvas.removeAttribute("style");
    },
    takeWindowSize() {
      if (!isSizeChanged) {
        return 0n;
      }
      isSizeChanged = false;
      canvas.width = width;
      canvas.height = height;
      return BigInt(width) << 32n | BigInt(height);
    },
    takeInputEvent(result, code, codeCapacity) {
      const event = inputEvents.shift();
      if (!event) {
        return 0;
      }
      const { written } = new TextEncoder().encodeInto(event.code ?? "", bytesAt(code, codeCapacity));
      const fields = view();
      fields.setInt32(result, event.type, true);
      fields.setInt32(result + 4, written, true);
      fields.setInt32(result + 8, event.button ?? 0, true);
      fields.setFloat32(result + 12, event.x ?? 0, true);
      fields.setFloat32(result + 16, event.y ?? 0, true);
      fields.setFloat32(result + 20, event.deltaX ?? 0, true);
      fields.setFloat32(result + 24, event.deltaY ?? 0, true);
      return 1;
    },
    readGamepads(address, count) {
      const gamepads = hasGamepads ? navigator.getGamepads() : [];
      for (let i = 0; i < count; i++) {
        writeGamepad(address + i * gamepadSize, gamepads[i]);
      }
    },
    isOnMac: () => navigator.platform.startsWith("Mac") ? 1 : 0,
    isWindowVisible: () => document.hidden ? 0 : 1,
    isWindowFocused: () => document.hasFocus() && document.activeElement === canvas ? 1 : 0,
  };
}

function createGpu(canvas) {
  const loading = document.getElementById("loading");
  const pipelines = createTable();
  const commandPools = createTable();
  const timelines = createTable();
  const textures = createTable();
  const samplers = createTable();
  const attachments = createTable();
  let device;
  let context;
  let heaps;
  let heapsSize = 0;
  let bindGroupLayout;
  let pipelineLayout;
  let keptDepthTarget = 0;
  const bindGroups = new Map();
  let emptyTexture;
  let emptySampler;

  const createTexture = (width, height, format, usage, sampleCount) => {
    const viewFormat = textureFormats[format];
    const textureFormat = viewFormat === canvasViewFormat ? canvasFormat : viewFormat;
    return device.createTexture({ size: [width, height], format: textureFormat, viewFormats: [viewFormat], usage, sampleCount });
  };

  const createView = texture => texture.createView({ format: texture.format === canvasFormat ? canvasViewFormat : texture.format });

  const getBindGroup = pool => {
    const depthTarget = keptDepthTarget === pool.depthTarget ? 0 : keptDepthTarget;
    const key = `${pool.colorTarget} ${depthTarget}`;
    let bindGroup = bindGroups.get(key);
    if (!bindGroup) {
      const entries = [
        { binding: 0, resource: { buffer: heaps } },
        { binding: 1, resource: { buffer: heaps, size: argumentsBindingSize } },
      ];
      for (let id = 1; id <= textureCount; id++) {
        entries.push({ binding: entries.length, resource: createView((id !== pool.colorTarget && textures.get(id)) || emptyTexture) });
      }
      entries.push({ binding: entries.length, resource: createView(attachments.get(depthTarget) ?? emptyTexture) });
      for (let id = 1; id <= samplerCount; id++) {
        entries.push({ binding: entries.length, resource: samplers.get(id) ?? emptySampler });
      }
      bindGroup = device.createBindGroup({ layout: bindGroupLayout, entries });
      bindGroups.set(key, bindGroup);
    }
    return bindGroup;
  };

  const functions = {
    async initializeGpu() {
      const adapter = await navigator.gpu?.requestAdapter();
      if (!adapter) {
        return 0;
      }
      const { maxBufferSize, maxStorageBufferBindingSize, maxTextureDimension2D } = adapter.limits;
      device = await adapter.requestDevice({ requiredLimits: { maxBufferSize, maxStorageBufferBindingSize, maxTextureDimension2D } });
      device.onuncapturederror = event => console.error(`WebGPU error: ${event.error.message}`);
      device.lost.then(lost => {
        if (lost.reason !== "destroyed") {
          console.error(`WebGPU error: The GPU is lost: ${lost.message}`);
        }
      });
      context = canvas.getContext("webgpu");
      context.configure({ device, format: canvasFormat, viewFormats: [canvasViewFormat], alphaMode: "opaque" });
      const visibility = GPUShaderStage.VERTEX | GPUShaderStage.FRAGMENT;
      const entries = [
        { binding: 0, visibility, buffer: { type: "read-only-storage" } },
        { binding: 1, visibility, buffer: { type: "read-only-storage", hasDynamicOffset: true } },
      ];
      for (let id = 1; id <= textureCount; id++) {
        entries.push({ binding: entries.length, visibility: GPUShaderStage.FRAGMENT, texture: {} });
      }
      entries.push({ binding: entries.length, visibility: GPUShaderStage.FRAGMENT, texture: { sampleType: "unfilterable-float" } });
      for (let id = 1; id <= samplerCount; id++) {
        entries.push({ binding: entries.length, visibility: GPUShaderStage.FRAGMENT, sampler: {} });
      }
      bindGroupLayout = device.createBindGroupLayout({ entries });
      emptyTexture = device.createTexture({ size: [1, 1], format: "rgba8unorm", usage: GPUTextureUsage.TEXTURE_BINDING });
      emptySampler = device.createSampler();
      pipelineLayout = device.createPipelineLayout({ bindGroupLayouts: [bindGroupLayout] });
      return 1;
    },
    shutdownGpu() {
      device?.destroy();
      device = undefined;
    },
    async waitForGpu() {
      await device?.queue.onSubmittedWorkDone();
    },
    waitForFrame() {
      return new Promise(resolve => {
        const finish = isFrame => {
          cancelAnimationFrame(request);
          document.removeEventListener("visibilitychange", hide);
          resolve(isFrame);
        };
        const hide = () => finish(0);
        const request = requestAnimationFrame(() => finish(1));
        document.addEventListener("visibilitychange", hide);
      });
    },
    resizeHeaps(size) {
      const bufferSize = (size >>> 0) + argumentsBindingSize;
      if (bufferSize > Math.min(device.limits.maxBufferSize, device.limits.maxStorageBufferBindingSize)) {
        return 0;
      }
      const usage = GPUBufferUsage.STORAGE | GPUBufferUsage.COPY_SRC | GPUBufferUsage.COPY_DST;
      const old = heaps;
      heaps = device.createBuffer({ size: bufferSize, usage });
      if (old) {
        const encoder = device.createCommandEncoder();
        encoder.copyBufferToBuffer(old, 0, heaps, 0, heapsSize);
        device.queue.submit([encoder.finish()]);
      }
      heapsSize = size >>> 0;
      bindGroups.clear();
      return 1;
    },
    writeHeaps(address, bytes, length) {
      device.queue.writeBuffer(heaps, address >>> 0, memory.buffer, bytes, length);
    },
    createTexture(width, height, format, isRenderTarget) {
      if (Math.max(width, height) > device.limits.maxTextureDimension2D) {
        return 0;
      }
      const usage = GPUTextureUsage.TEXTURE_BINDING | GPUTextureUsage.COPY_DST | (isRenderTarget ? GPUTextureUsage.RENDER_ATTACHMENT : 0);
      bindGroups.clear();
      return textures.add(createTexture(width, height, format, usage, 1));
    },
    destroyTexture(texture) {
      textures.get(texture).destroy();
      textures.remove(texture);
      bindGroups.clear();
    },
    createAttachment(width, height, format, isMultisampled) {
      if (Math.max(width, height) > device.limits.maxTextureDimension2D) {
        return 0;
      }
      const usage = GPUTextureUsage.RENDER_ATTACHMENT | (isMultisampled ? 0 : GPUTextureUsage.TEXTURE_BINDING);
      return attachments.add(createTexture(width, height, format, usage, isMultisampled ? multisampledSampleCount : 1));
    },
    destroyAttachment(attachment) {
      attachments.get(attachment).destroy();
      attachments.remove(attachment);
      keptDepthTarget = keptDepthTarget === attachment ? 0 : keptDepthTarget;
      bindGroups.clear();
    },
    createSampler(filter, wrap) {
      const options = { magFilter: filters[filter], minFilter: filters[filter], addressModeU: wraps[wrap], addressModeV: wraps[wrap] };
      bindGroups.clear();
      return samplers.add(device.createSampler(options));
    },
    destroySampler(sampler) {
      samplers.remove(sampler);
      bindGroups.clear();
    },
    async createRenderPipeline(shader, shaderLength, vertex, vertexLength, fragment, fragmentLength, colorFormat, isMultisampled, blend, cull, hasDepthTarget, depthCompare, isDepthWritten) {
      const module = device.createShaderModule({ code: textAt(shader, shaderLength) });
      const options = {
        layout: pipelineLayout,
        vertex: { module, entryPoint: textAt(vertex, vertexLength) },
        fragment: { module, entryPoint: textAt(fragment, fragmentLength), targets: [{ format: textureFormats[colorFormat], blend: blends[blend] }] },
        primitive: { cullMode: culls[cull], frontFace: "ccw" },
        multisample: { count: isMultisampled ? multisampledSampleCount : 1 },
      };
      if (hasDepthTarget) {
        options.depthStencil = { format: depthFormat, depthCompare: compares[depthCompare], depthWriteEnabled: isDepthWritten !== 0 };
      }
      try {
        return pipelines.add(await device.createRenderPipelineAsync(options));
      } catch (error) {
        console.error(`WebGPU error: ${error.message}`);
        return 0;
      }
    },
    destroyRenderPipeline: pipeline => pipelines.remove(pipeline),
    createCommands: () => commandPools.add({}),
    destroyCommands: commands => commandPools.remove(commands),
    beginCommands(commands) {
      commandPools.get(commands).encoder = device.createCommandEncoder();
    },
    copyToTexture(commands, address, textureId) {
      const { encoder } = commandPools.get(commands);
      const texture = textures.get(textureId);
      const { width, height } = texture;
      const rowSize = width * 4;
      const isCopiedWhole = rowSize % copyRowAlignment === 0;
      const rowCount = isCopiedWhole ? height : 1;
      const bytesPerRow = isCopiedWhole ? rowSize : undefined;
      for (let y = 0; y < height; y += rowCount) {
        const offset = (address >>> 0) + y * rowSize;
        encoder.copyBufferToTexture({ buffer: heaps, offset, bytesPerRow }, { texture, origin: [0, y] }, [width, rowCount]);
      }
    },
    beginRenderPass(commands, colorTarget, multisampledTarget, r, g, b, a, depthTarget, clearDepth, isDepthKept) {
      const pool = commandPools.get(commands);
      pool.colorTarget = colorTarget;
      pool.depthTarget = depthTarget;
      const colorAttachment = {
        view: createView(textures.get(colorTarget) ?? context.getCurrentTexture()),
        clearValue: { r, g, b, a },
        loadOp: "clear",
        storeOp: "store",
      };
      if (multisampledTarget) {
        colorAttachment.resolveTarget = colorAttachment.view;
        colorAttachment.view = createView(attachments.get(multisampledTarget));
        colorAttachment.storeOp = "discard";
      }
      const renderPass = { colorAttachments: [colorAttachment] };
      if (depthTarget) {
        keptDepthTarget = isDepthKept ? depthTarget : keptDepthTarget;
        renderPass.depthStencilAttachment = {
          view: createView(attachments.get(depthTarget)),
          depthClearValue: clearDepth,
          depthLoadOp: "clear",
          depthStoreOp: isDepthKept ? "store" : "discard",
        };
      }
      pool.pass = pool.encoder.beginRenderPass(renderPass);
      if (!colorTarget) {
        loading.remove();
      }
    },
    setViewport(commands, x, y, width, height) {
      commandPools.get(commands).pass.setViewport(x, y, width, height, 0, 1);
    },
    bindRenderPipeline(commands, pipeline) {
      commandPools.get(commands).pass.setPipeline(pipelines.get(pipeline));
    },
    draw(commands, address, vertexCount, instanceCount) {
      const pool = commandPools.get(commands);
      pool.pass.setBindGroup(0, getBindGroup(pool), [address >>> 0]);
      pool.pass.draw(vertexCount, instanceCount);
    },
    endRenderPass(commands) {
      commandPools.get(commands).pass.end();
    },
    submit(commands, timelineId, value) {
      const timeline = timelines.get(timelineId);
      device.queue.submit([commandPools.get(commands).encoder.finish()]);
      device.queue.onSubmittedWorkDone().then(() => {
        timeline.completedValue = value;
      }, () => {});
    },
    createTimeline: () => timelines.add({ completedValue: 0n }),
    destroyTimeline: timeline => timelines.remove(timeline),
    getCompletedValue: timeline => timelines.get(timeline).completedValue,
  };
  for (const name of ["initializeGpu", "waitForGpu", "waitForFrame", "createRenderPipeline"]) {
    functions[name] = new WebAssembly.Suspending(functions[name]);
  }
  return functions;
}

async function start(module) {
  const canvas = document.getElementById("window");
  const commandLine = [module, ...location.search.slice(1).split("&").filter(argument => argument.startsWith("--")).map(decodeURIComponent)];
  const imports = {
    wasi_snapshot_preview1: createSystem(commandLine),
    dna: { ...createWindow(canvas), ...createGpu(canvas) },
  };
  const { instance } = await WebAssembly.instantiateStreaming(fetch(module), imports);
  memory = instance.exports.memory;
  try {
    await WebAssembly.promising(instance.exports._start)();
    return 0;
  } catch (error) {
    if (error instanceof Exit) {
      return error.code;
    }
    throw error;
  }
}

export async function run(module) {
  const message = document.getElementById("message");
  if (!("Suspending" in WebAssembly)) {
    message.textContent = "This game needs a newer browser, such as the latest Chrome.";
    return;
  }
  try {
    const code = await start(module);
    console.log(`The game ended with exit code ${code}.`);
    message.textContent = code === 0 ? "The game ended." : "The game stopped. The browser's console says why.";
  } catch (error) {
    console.error(error);
    message.textContent = "The game stopped. The browser's console says why.";
  }
}
