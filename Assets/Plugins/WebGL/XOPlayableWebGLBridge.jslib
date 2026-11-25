mergeInto(LibraryManager.library, {
    XOPlayable_InitSDK: function (callbackObjNamePtr) {
        var cbObj = 'XOGameManager';
        try {
            if (callbackObjNamePtr) {
                var parsed = UTF8ToString(callbackObjNamePtr);
                if (parsed) cbObj = parsed;
            }
        } catch (e) {}

        try {
            if (typeof window !== 'undefined') {
                // Unlock WebGL AudioContext cleanly on init and on user interaction (let Unity 6 onstatechange drain pending sounds)
                var unlockAudio = function () {
                    try {
                        var wa = (typeof WEBAudio !== 'undefined' && WEBAudio)
                            ? WEBAudio
                            : ((typeof Module !== 'undefined' && Module.WEBAudio) ? Module.WEBAudio : null);
                        if (wa && wa.audioContext) {
                            var ctx = wa.audioContext;
                            if ((ctx.state === 'suspended' || ctx.state === 'interrupted') && typeof ctx.resume === 'function') {
                                ctx.resume().then(function () {
                                    try { SendMessage(cbObj, 'OnAudioContextResumed', ''); } catch (e) {}
                                }).catch(function () {});
                            } else if (ctx.state === 'running' && !window.__xoNotifiedAudioRunning) {
                                window.__xoNotifiedAudioRunning = true;
                                try { SendMessage(cbObj, 'OnAudioContextResumed', ''); } catch (e) {}
                            }
                        }
                    } catch (err) {}
                };
                window.__xoUnlockAudioFn = unlockAudio;
                unlockAudio();

                if (!window.__xoAudioUnlockBound) {
                    window.__xoAudioUnlockBound = true;
                    window.addEventListener('pointerdown', unlockAudio, { passive: true, capture: true });
                    window.addEventListener('mousedown', unlockAudio, { passive: true, capture: true });
                    window.addEventListener('touchstart', unlockAudio, { passive: true, capture: true });
                    window.addEventListener('click', unlockAudio, { passive: true, capture: true });
                    window.addEventListener('keydown', unlockAudio, { passive: true, capture: true });
                }

                // Attach browser visibility/blur mute hooks once for non-YouTube containers
                if (!window.__xoPlayableLifecycleBound && typeof document !== 'undefined') {
                    window.__xoPlayableLifecycleBound = true;
                    var syncHidden = function (hidden) {
                        try {
                            SendMessage(cbObj, 'OnBrowserVisibilityChanged', hidden ? 1 : 0);
                        } catch (err) {}
                    };
                    document.addEventListener('visibilitychange', function () {
                        var hidden = !!document.hidden;
                        syncHidden(hidden);
                        if (!hidden) unlockAudio();
                    });
                    window.addEventListener('blur', function () {
                        if (document.hidden) syncHidden(true);
                    });
                    window.addEventListener('focus', function () {
                        syncHidden(false);
                        unlockAudio();
                    });
                    window.addEventListener('pointerdown', function () { syncHidden(false); }, { passive: true, capture: true });
                    window.addEventListener('pagehide', function () { syncHidden(true); });
                }

                // Strictly verify ancestor origin / referrer is actually YouTube before binding YouTube Playables audio/pause hooks
                var ytHostRegex = /(^|\/\/|\.)(youtube\.com|youtu\.be|youtube-nocookie\.com|googleusercontent\.com|ytimg\.com)(\/|:|$)/i;
                var isYouTubeHost = false;
                try {
                    var origins = window.location && window.location.ancestorOrigins;
                    if (origins && origins.length > 0) {
                        for (var oi = 0; oi < origins.length; oi++) {
                            if (ytHostRegex.test(origins[oi] || '')) {
                                isYouTubeHost = true;
                                break;
                            }
                        }
                    } else if (typeof document !== 'undefined' && document.referrer) {
                        isYouTubeHost = ytHostRegex.test(document.referrer);
                    }
                } catch (e) {}

                // YouTube Playables SDK lifecycle hooks (only when hosted inside a real YouTube Playables iframe)
                var isYouTubeIframe = isYouTubeHost && (window.self !== window.top) && window.ytgame && (window.ytgame.IN_PLAYABLES_ENV === true);
                if (window.ytgame) {
                    if (window.ytgame.game && typeof window.ytgame.game.firstFrameReady === 'function') {
                        window.ytgame.game.firstFrameReady();
                    }
                    if (window.ytgame.game && typeof window.ytgame.game.gameReady === 'function') {
                        window.ytgame.game.gameReady();
                    }
                    if (isYouTubeIframe && window.ytgame.system) {
                        if (typeof window.ytgame.system.isAudioEnabled === 'function') {
                            SendMessage(cbObj, 'OnExternalAudioStateChanged', window.ytgame.system.isAudioEnabled() ? 1 : 0);
                        }
                        if (typeof window.ytgame.system.onAudioEnabledChange === 'function') {
                            window.ytgame.system.onAudioEnabledChange(function (isAudioEnabled) {
                                SendMessage(cbObj, 'OnExternalAudioStateChanged', isAudioEnabled ? 1 : 0);
                            });
                        }
                        if (typeof window.ytgame.system.onPause === 'function') {
                            window.ytgame.system.onPause(function () {
                                SendMessage(cbObj, 'OnExternalPauseStateChanged', 1);
                            });
                        }
                        if (typeof window.ytgame.system.onResume === 'function') {
                            window.ytgame.system.onResume(function () {
                                SendMessage(cbObj, 'OnExternalPauseStateChanged', 0);
                            });
                        }
                    }
                }
            }
        } catch (e) {
            console.warn('[XOPlayable] SDK Init warning:', e);
        }
    },

    XOPlayable_TriggerCTA: function (urlPtr) {
        var url = urlPtr ? UTF8ToString(urlPtr) : '';
        try {
            // 1. Google Ads App Campaign HTML5 Playable ExitApi
            if (typeof window !== 'undefined' && window.ExitApi && typeof window.ExitApi.exit === 'function') {
                window.ExitApi.exit();
                return;
            }
            // 2. MRAID 2.0 (AppLovin, Unity Ads, Vungle, etc.)
            if (typeof window !== 'undefined' && window.mraid && typeof window.mraid.open === 'function') {
                if (url) window.mraid.open(url);
                return;
            }
            // 3. ironSource DAPI
            if (typeof window !== 'undefined' && window.dapi && typeof window.dapi.openStoreUrl === 'function') {
                window.dapi.openStoreUrl();
                return;
            }
            // 4. Meta / Facebook Playable Ad
            if (typeof window !== 'undefined' && window.FbPlayableAd && typeof window.FbPlayableAd.onCTAClick === 'function') {
                window.FbPlayableAd.onCTAClick();
                return;
            }
            // 5. Fallback standard browser open (skipped in standalone playable mode when url is empty)
            if (typeof window !== 'undefined' && url) {
                window.open(url, '_blank');
            }
        } catch (e) {
            if (typeof window !== 'undefined' && url) {
                window.open(url, '_blank');
            }
        }
    },

    XOPlayable_SendScore: function (score) {
        try {
            if (typeof window !== 'undefined' && window.ytgame && window.ytgame.engagement && typeof window.ytgame.engagement.sendScore === 'function') {
                window.ytgame.engagement.sendScore({ value: score });
            }
        } catch (e) {
            console.warn('[XOPlayable] SendScore warning:', e);
        }
    },

    XOPlayable_TriggerHaptic: function (durationMs) {
        try {
            if (typeof navigator !== 'undefined' && typeof navigator.vibrate === 'function') {
                navigator.vibrate(durationMs);
            }
        } catch (e) {
            // Ignore on unsupported browsers
        }
    },

    // edge: 0=left, 1=right, 2=top, 3=bottom -> normalized fraction of window width/height
    XOPlayable_GetSafeAreaInsetNorm: function (edge) {
        try {
            if (typeof window === 'undefined' || typeof document === 'undefined' || !document.body) return 0;
            var probe = window._xoSafeAreaProbe;
            if (!probe || !probe.parentNode) {
                probe = document.createElement('div');
                probe.id = 'xo-safe-area-probe';
                probe.style.cssText = 'position:fixed;left:0;top:0;width:0;height:0;visibility:hidden;pointer-events:none;padding:env(safe-area-inset-top,0px) env(safe-area-inset-right,0px) env(safe-area-inset-bottom,0px) env(safe-area-inset-left,0px);';
                document.body.appendChild(probe);
                window._xoSafeAreaProbe = probe;
            }
            var cs = window.getComputedStyle(probe);
            var w = Math.max(1, window.innerWidth || document.documentElement.clientWidth || 1);
            var h = Math.max(1, window.innerHeight || document.documentElement.clientHeight || 1);
            var px = 0;
            if (edge === 0) px = parseFloat(cs.paddingLeft) || 0;
            else if (edge === 1) px = parseFloat(cs.paddingRight) || 0;
            else if (edge === 2) px = parseFloat(cs.paddingTop) || 0;
            else if (edge === 3) px = parseFloat(cs.paddingBottom) || 0;
            var denom = (edge === 0 || edge === 1) ? w : h;
            return Math.max(0, Math.min(0.25, px / denom));
        } catch (e) {
            return 0;
        }
    },

    XOPlayable_UnlockAudio: function () {
        try {
            if (typeof window !== 'undefined' && typeof window.__xoUnlockAudioFn === 'function') {
                window.__xoUnlockAudioFn();
                return;
            }
            var wa = (typeof WEBAudio !== 'undefined' && WEBAudio)
                ? WEBAudio
                : ((typeof Module !== 'undefined' && Module.WEBAudio) ? Module.WEBAudio : null);
            if (wa && wa.audioContext) {
                var ctx = wa.audioContext;
                if ((ctx.state === 'suspended' || ctx.state === 'interrupted') && typeof ctx.resume === 'function') {
                    ctx.resume().catch(function () {});
                }
            }
        } catch (e) {}
    }
});
