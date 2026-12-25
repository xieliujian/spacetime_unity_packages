var SpacetimeWeChatNativeLibrary = {
  $SPWXBridge: {
    root: '/spacetime-wechat',
    lastError: '',
    downloads: {},
    nextDownloadHandle: 1,

    isReady: function () {
      return typeof wx !== 'undefined' && !!wx && typeof wx.getFileSystemManager === 'function' &&
        !!wx.env && typeof wx.env.USER_DATA_PATH === 'string' && wx.env.USER_DATA_PATH.length > 0;
    },

    setError: function (error) {
      if (!error) {
        this.lastError = 'unknown WeChat native error';
        return;
      }
      if (typeof error === 'string') {
        this.lastError = error;
        return;
      }
      this.lastError = error.errMsg || error.message || String(error);
    },

    clearError: function () {
      this.lastError = '';
    },

    toBytes: function (data) {
      if (!data) {
        return new Uint8Array(0);
      }
      if (data instanceof ArrayBuffer) {
        return new Uint8Array(data);
      }
      if (data.buffer instanceof ArrayBuffer) {
        return new Uint8Array(data.buffer, data.byteOffset || 0, data.byteLength);
      }
      return new Uint8Array(data);
    },

    mapPath: function (virtualPath) {
      if (!this.isReady()) {
        throw new Error('WeChat file system is unavailable');
      }
      if (typeof virtualPath !== 'string' || virtualPath.length === 0) {
        throw new Error('WeChat virtual path is empty');
      }
      var isRoot = virtualPath === this.root;
      var isChild = virtualPath.indexOf(this.root + '/') === 0;
      if (!isRoot && !isChild) {
        throw new Error('path is outside WeChat virtual root: ' + virtualPath);
      }
      if (virtualPath.indexOf('/../') >= 0 || virtualPath.endsWith('/..') || virtualPath.indexOf('/./') >= 0 ||
        virtualPath.endsWith('/.')) {
        throw new Error('WeChat virtual path contains traversal segment');
      }
      var suffix = virtualPath.substring(this.root.length);
      var userDataPath = wx.env.USER_DATA_PATH.replace(/\/+$/, '');
      return userDataPath + suffix;
    },

    exists: function (realPath) {
      try {
        wx.getFileSystemManager().accessSync(realPath);
        return true;
      } catch (error) {
        return false;
      }
    },

    ensureDirectory: function (realDirectory) {
      if (!realDirectory) {
        return;
      }
      var normalized = realDirectory.replace(/\/+$/, '');
      if (!normalized) {
        normalized = realDirectory;
      }
      if (this.exists(normalized)) {
        return;
      }
      wx.getFileSystemManager().mkdirSync(normalized, true);
    },

    removeIfExists: function (realPath) {
      if (!this.exists(realPath)) {
        return;
      }
      wx.getFileSystemManager().unlinkSync(realPath);
    },

    readBytes: function (realPath) {
      return this.toBytes(wx.getFileSystemManager().readFileSync(realPath));
    },

    readSafeAreaInsets: function () {
      var info = null;
      if (typeof wx.getWindowInfo === 'function') {
        info = wx.getWindowInfo();
      } else if (typeof wx.getSystemInfoSync === 'function') {
        info = wx.getSystemInfoSync();
      }
      if (!info || !info.safeArea) {
        return null;
      }

      var safeArea = info.safeArea;
      var screenWidth = typeof info.screenWidth === 'number' ? info.screenWidth : 0;
      var screenHeight = typeof info.screenHeight === 'number' ? info.screenHeight : 0;
      var pixelRatio = typeof info.pixelRatio === 'number' && info.pixelRatio > 0 ? info.pixelRatio : 1;
      if (screenWidth <= 0 || screenHeight <= 0) {
        return null;
      }

      return {
        left: Math.max(0, Math.round(safeArea.left * pixelRatio)),
        top: Math.max(0, Math.round(safeArea.top * pixelRatio)),
        right: Math.max(0, Math.round((screenWidth - safeArea.right) * pixelRatio)),
        bottom: Math.max(0, Math.round((screenHeight - safeArea.bottom) * pixelRatio))
      };
    },

    allocateBytes: function (bytes) {
      var length = bytes ? bytes.byteLength : 0;
      var pointer = _malloc(length > 0 ? length : 1);
      if (!pointer) {
        throw new Error('out of memory while allocating WeChat file bytes');
      }
      if (length > 0) {
        HEAPU8.set(bytes, pointer);
      }
      return { pointer: pointer, length: length };
    },

    allocateString: function (value) {
      var text = value || '';
      var size = lengthBytesUTF8(text) + 1;
      var pointer = _malloc(size);
      if (!pointer) {
        return 0;
      }
      stringToUTF8(text, pointer, size);
      return pointer;
    }
  },

  SPWX_IsSupported: function () {
    try {
      return SPWXBridge.isReady() ? 1 : 0;
    } catch (error) {
      console.error('[spacetime-wechat] SPWX_IsSupported failed: ' +
        (error && (error.stack || error.message || error)));
      return 0;
    }
  },

  SPWX_GetSafeAreaInsets: function (leftPointer, topPointer, rightPointer, bottomPointer) {
    try {
      SPWXBridge.clearError();
      var insets = SPWXBridge.readSafeAreaInsets();
      if (!insets) {
        return 0;
      }
      if (leftPointer) {
        HEAP32[leftPointer >> 2] = insets.left;
      }
      if (topPointer) {
        HEAP32[topPointer >> 2] = insets.top;
      }
      if (rightPointer) {
        HEAP32[rightPointer >> 2] = insets.right;
      }
      if (bottomPointer) {
        HEAP32[bottomPointer >> 2] = insets.bottom;
      }
      return 1;
    } catch (error) {
      SPWXBridge.setError(error);
      return 0;
    }
  },

  SPWX_TakeLastError: function () {
    var message = SPWXBridge.lastError || '';
    SPWXBridge.lastError = '';
    return SPWXBridge.allocateString(message);
  },

  SPWX_Free: function (pointer) {
    if (pointer) {
      _free(pointer);
    }
  },

  SPWX_FileExists: function (pathPointer) {
    try {
      SPWXBridge.clearError();
      var realPath = SPWXBridge.mapPath(UTF8ToString(pathPointer));
      return SPWXBridge.exists(realPath) ? 1 : 0;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_CreateDirectory: function (pathPointer) {
    try {
      SPWXBridge.clearError();
      var realPath = SPWXBridge.mapPath(UTF8ToString(pathPointer));
      SPWXBridge.ensureDirectory(realPath);
      return 0;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_ReadAllBytes: function (pathPointer, outLengthPointer) {
    try {
      SPWXBridge.clearError();
      var realPath = SPWXBridge.mapPath(UTF8ToString(pathPointer));
      var bytes = SPWXBridge.readBytes(realPath);
      var allocation = SPWXBridge.allocateBytes(bytes);
      if (outLengthPointer) {
        HEAP32[outLengthPointer >> 2] = allocation.length;
      }
      return allocation.pointer;
    } catch (error) {
      SPWXBridge.setError(error);
      if (outLengthPointer) {
        HEAP32[outLengthPointer >> 2] = -1;
      }
      return 0;
    }
  },

  SPWX_ReadPackageFile: function (packagePathPointer, outLengthPointer) {
    try {
      SPWXBridge.clearError();
      var packagePath = UTF8ToString(packagePathPointer);
      if (!packagePath || packagePath.charAt(0) === '/' || packagePath.indexOf('..') >= 0) {
        throw new Error('invalid WeChat package path: ' + packagePath);
      }
      var bytes = SPWXBridge.readBytes(packagePath);
      var allocation = SPWXBridge.allocateBytes(bytes);
      if (outLengthPointer) {
        HEAP32[outLengthPointer >> 2] = allocation.length;
      }
      return allocation.pointer;
    } catch (error) {
      SPWXBridge.setError(error);
      if (outLengthPointer) {
        HEAP32[outLengthPointer >> 2] = -1;
      }
      return 0;
    }
  },

  SPWX_WriteAllBytes: function (pathPointer, dataPointer, length) {
    try {
      SPWXBridge.clearError();
      var realPath = SPWXBridge.mapPath(UTF8ToString(pathPointer));
      var fs = wx.getFileSystemManager();
      if (length > 0) {
        var source = HEAPU8.subarray(dataPointer, dataPointer + length);
        var copy = new Uint8Array(length);
        copy.set(source);
        fs.writeFileSync(realPath, copy.buffer);
      } else {
        fs.writeFileSync(realPath, '');
      }
      return 0;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_AppendAllBytes: function (pathPointer, dataPointer, length) {
    try {
      SPWXBridge.clearError();
      var realPath = SPWXBridge.mapPath(UTF8ToString(pathPointer));
      var fs = wx.getFileSystemManager();
      if (length <= 0) {
        if (!SPWXBridge.exists(realPath)) {
          fs.writeFileSync(realPath, '');
        }
        return 0;
      }
      var source = HEAPU8.subarray(dataPointer, dataPointer + length);
      var copy = new Uint8Array(length);
      copy.set(source);
      if (SPWXBridge.exists(realPath)) {
        fs.appendFileSync(realPath, copy.buffer);
      } else {
        fs.writeFileSync(realPath, copy.buffer);
      }
      return 0;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_CopyFile: function (sourcePointer, destinationPointer) {
    try {
      SPWXBridge.clearError();
      var sourcePath = SPWXBridge.mapPath(UTF8ToString(sourcePointer));
      var destinationPath = SPWXBridge.mapPath(UTF8ToString(destinationPointer));
      wx.getFileSystemManager().copyFileSync(sourcePath, destinationPath);
      return 0;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_ReplaceFile: function (sourcePointer, destinationPointer) {
    try {
      SPWXBridge.clearError();
      var sourcePath = SPWXBridge.mapPath(UTF8ToString(sourcePointer));
      var destinationPath = SPWXBridge.mapPath(UTF8ToString(destinationPointer));
      var fs = wx.getFileSystemManager();
      try {
        fs.renameSync(sourcePath, destinationPath);
        return 0;
      } catch (renameError) {
        if (!SPWXBridge.exists(destinationPath)) {
          throw renameError;
        }
      }
      var backupPath = destinationPath + '.wxreplace.bak';
      SPWXBridge.removeIfExists(backupPath);
      fs.renameSync(destinationPath, backupPath);
      try {
        fs.renameSync(sourcePath, destinationPath);
      } catch (replaceError) {
        try {
          fs.renameSync(backupPath, destinationPath);
        } catch (restoreError) {
          SPWXBridge.setError(restoreError);
        }
        throw replaceError;
      }
      try {
        fs.unlinkSync(backupPath);
      } catch (cleanupError) {
      }
      return 0;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_DeleteFile: function (pathPointer) {
    try {
      SPWXBridge.clearError();
      var realPath = SPWXBridge.mapPath(UTF8ToString(pathPointer));
      SPWXBridge.removeIfExists(realPath);
      return 0;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_GetFileLength: function (pathPointer) {
    try {
      SPWXBridge.clearError();
      var realPath = SPWXBridge.mapPath(UTF8ToString(pathPointer));
      var stat = wx.getFileSystemManager().statSync(realPath);
      return typeof stat.size === 'number' ? stat.size : -1;
    } catch (error) {
      SPWXBridge.setError(error);
      return -1;
    }
  },

  SPWX_DownloadStart: function (urlPointer, destinationPointer, maxBytes, timeoutMilliseconds) {
    try {
      var bridge = SPWXBridge;
      bridge.clearError();
      if (!bridge.isReady()) {
        throw new Error('WeChat download API is unavailable');
      }
      var url = UTF8ToString(urlPointer);
      var realDestination = bridge.mapPath(UTF8ToString(destinationPointer));
      var lastSlash = realDestination.lastIndexOf('/');
      if (lastSlash > 0) {
        bridge.ensureDirectory(realDestination.substring(0, lastSlash));
      }
      bridge.removeIfExists(realDestination);
      var handle = bridge.nextDownloadHandle++;
      var record = {
        state: 0,
        bytes: 0,
        error: '',
        task: null,
        destination: realDestination,
        maxBytes: maxBytes,
        disposed: false
      };
      bridge.downloads[handle] = record;
      var task = wx.downloadFile({
        url: url,
        filePath: realDestination,
        timeout: timeoutMilliseconds,
        success: function (response) {
          if (record.disposed || record.state !== 0) {
            return;
          }
          var statusCode = response && typeof response.statusCode === 'number' ? response.statusCode : 0;
          if (statusCode < 200 || statusCode >= 300) {
            record.state = -1;
            record.error = 'HTTP ' + statusCode;
            try {
              bridge.removeIfExists(record.destination);
            } catch (cleanupError) {
            }
            return;
          }
          try {
            var fileLength = wx.getFileSystemManager().statSync(record.destination).size;
            record.bytes = fileLength;
            if (record.maxBytes >= 0 && fileLength > record.maxBytes) {
              record.state = -1;
              record.error = 'download exceeds maximum size';
              bridge.removeIfExists(record.destination);
              return;
            }
            record.state = 1;
          } catch (statError) {
            record.state = -1;
            record.error = statError.errMsg || statError.message || String(statError);
          }
        },
        fail: function (error) {
          if (record.disposed || record.state !== 0) {
            return;
          }
          record.state = -1;
          record.error = error && (error.errMsg || error.message) ? (error.errMsg || error.message) :
            'WeChat download failed';
          try {
            bridge.removeIfExists(record.destination);
          } catch (cleanupError) {
          }
        }
      });
      record.task = task;
      if (task && typeof task.onProgressUpdate === 'function') {
        task.onProgressUpdate(function (progress) {
          if (record.disposed || record.state !== 0 || !progress) {
            return;
          }
          var written = typeof progress.totalBytesWritten === 'number' ? progress.totalBytesWritten : 0;
          if (written > record.bytes) {
            record.bytes = written;
          }
          if (record.maxBytes >= 0 && written > record.maxBytes) {
            record.state = -1;
            record.error = 'download exceeds maximum size';
            try {
              task.abort();
            } catch (abortError) {
            }
          }
        });
      }
      return handle;
    } catch (error) {
      SPWXBridge.setError(error);
      return 0;
    }
  },

  SPWX_DownloadPollState: function (handle) {
    var record = SPWXBridge.downloads[handle];
    if (!record) {
      SPWXBridge.lastError = 'WeChat download handle is invalid';
      return -2;
    }
    if (record.state < 0) {
      SPWXBridge.lastError = record.error || 'WeChat download failed';
    }
    return record.state;
  },

  SPWX_DownloadDownloadedBytes: function (handle) {
    var record = SPWXBridge.downloads[handle];
    return record && typeof record.bytes === 'number' ? record.bytes : 0;
  },

  SPWX_DownloadDispose: function (handle, deletePartial) {
    var record = SPWXBridge.downloads[handle];
    if (!record) {
      return;
    }
    record.disposed = true;
    if (record.state === 0 && record.task && typeof record.task.abort === 'function') {
      try {
        record.task.abort();
      } catch (error) {
      }
    }
    if (deletePartial) {
      try {
        SPWXBridge.removeIfExists(record.destination);
      } catch (error) {
      }
    }
    delete SPWXBridge.downloads[handle];
  }
};

autoAddDeps(SpacetimeWeChatNativeLibrary, '$SPWXBridge');
mergeInto(LibraryManager.library, SpacetimeWeChatNativeLibrary);
