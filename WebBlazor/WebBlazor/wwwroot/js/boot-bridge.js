(function () {
    var TAG = '[BootBridge]';

    window.bootBridge = {
        _ref: null,
        _pending: false,

        register: function (dotnetRef) {
            this._ref = dotnetRef;
            console.log(TAG, 'Server bridge registered');
            if (this._pending) {
                this._pending = false;
                this.notifyWasmReady('pending-after-register');
            }
        },

        notifyWasmReady: function (source) {
            source = source || 'wasm';
            if (!this._ref) {
                console.log(TAG, 'WASM ready, waiting for Server bridge', source);
                this._pending = true;
                return;
            }
            console.log(TAG, 'notifyWasmReady -> Server', source, '(Server 侧另有 HideLoadingDelayMs 延迟后关闭)');
            this._ref.invokeMethodAsync('OnWasmReady', source);
        }
    };

    // 兜底：WASM/Test 组件未能通知时也要关闭首屏 loading，避免页面一直被遮罩挡住
    setTimeout(function () {
        window.bootBridge.notifyWasmReady('timeout-fallback');
    }, 8000);
})();
