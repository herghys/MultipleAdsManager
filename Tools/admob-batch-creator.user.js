// ==UserScript==
// @name         MultipleAds - AdMob Batch Creator
// @namespace    https://github.com/herghys/MultipleAdsManager
// @version      1.0.2
// @description  Batch-create AdMob Apps and Ad Units, auto-capture App ID & Ad Unit IDs to local storage, and export per-App JSON for Unity MultipleAdsManager.
// @author       Herghys
// @match        https://admob.google.com/*
// @match        https://apps.admob.com/*
// @grant        GM_getValue
// @grant        GM_setValue
// @grant        GM_setClipboard
// @run-at       document-idle
// ==/UserScript==

(function () {
    'use strict';

    if (window.__MULTIPLE_ADS_ADMOB_HELPER__) return;
    window.__MULTIPLE_ADS_ADMOB_HELPER__ = true;

    const STORAGE_KEY = 'multipleads_admob_batch_v1';
    const PENDING_JOB_KEY = 'multipleads_admob_pending_job_v1';
    const GOOGLE_TEST_PUB_ID = '3940256099942544';
    const APP_ID_REGEX = /ca-app-pub-(\d{16})~(\d{10})/g;
    const AD_UNIT_ID_REGEX = /ca-app-pub-(\d{16})\/(\d{10})/g;

    const AD_TYPES = [
        { value: 'Banner', label: 'Banner', admobHeading: 'banner' },
        { value: 'Interstitial', label: 'Interstitial', admobHeading: 'interstitial' },
        { value: 'Rewarded', label: 'Rewarded', admobHeading: 'rewarded' },
        { value: 'RewardedInterstitial', label: 'Rewarded Interstitial', admobHeading: 'rewarded interstitial' },
        { value: 'AppOpen', label: 'App Open', admobHeading: 'app open' }
    ];

    function isRewardType(adType) {
        return adType === 'Rewarded' || adType === 'RewardedInterstitial';
    }

    function uid() {
        return 'id_' + Date.now().toString(36) + '_' + Math.random().toString(36).slice(2, 8);
    }

    function sleep(ms) {
        return new Promise((resolve) => setTimeout(resolve, ms));
    }

    function copyText(text) {
        if (!text) return false;
        try {
            if (typeof GM_setClipboard === 'function') {
                GM_setClipboard(text, 'text');
                return true;
            }
        } catch (_) { /* fallback below */ }
        try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(text);
                return true;
            }
        } catch (_) { /* fallback below */ }
        try {
            const ta = document.createElement('textarea');
            ta.value = text;
            ta.style.position = 'fixed';
            ta.style.opacity = '0';
            document.body.appendChild(ta);
            ta.select();
            document.execCommand('copy');
            ta.remove();
            return true;
        } catch (_) {
            return false;
        }
    }

    function loadStore() {
        let raw = null;
        try {
            if (typeof GM_getValue === 'function') {
                raw = GM_getValue(STORAGE_KEY, null);
            }
        } catch (_) { /* fallback */ }
        if (!raw) {
            try {
                raw = localStorage.getItem(STORAGE_KEY);
            } catch (_) { /* ignore */ }
        }
        if (raw) {
            try {
                const parsed = typeof raw === 'string' ? JSON.parse(raw) : raw;
                if (parsed && typeof parsed === 'object' && Array.isArray(parsed.apps)) {
                    if (!parsed.ui) parsed.ui = {};
                    if (typeof parsed.ui.autoAssign !== 'boolean') parsed.ui.autoAssign = true;
                    return parsed;
                }
            } catch (_) { /* fall through to default */ }
        }
        const firstApp = createEmptyApp('My Game', 'com.company.mygame');
        return {
            activeAppId: firstApp.id,
            apps: [firstApp],
            ui: {
                collapsed: false,
                activeTab: 'app',
                platform: 'android',
                autoAssign: true
            }
        };
    }

    function saveStore() {
        const payload = JSON.stringify(state);
        try {
            if (typeof GM_setValue === 'function') {
                GM_setValue(STORAGE_KEY, payload);
            }
        } catch (_) { /* fallback */ }
        try {
            localStorage.setItem(STORAGE_KEY, payload);
        } catch (_) { /* ignore */ }
    }

    function savePendingJob(job) {
        const payload = JSON.stringify({ ...job, ts: Date.now() });
        try {
            if (typeof GM_setValue === 'function') GM_setValue(PENDING_JOB_KEY, payload);
        } catch (_) { /* ignore */ }
        try {
            localStorage.setItem(PENDING_JOB_KEY, payload);
        } catch (_) { /* ignore */ }
    }

    function consumePendingJob() {
        let raw = null;
        try {
            if (typeof GM_getValue === 'function') raw = GM_getValue(PENDING_JOB_KEY, null);
        } catch (_) { /* ignore */ }
        if (!raw) {
            try {
                raw = localStorage.getItem(PENDING_JOB_KEY);
            } catch (_) { /* ignore */ }
        }
        try {
            if (typeof GM_setValue === 'function') GM_setValue(PENDING_JOB_KEY, '');
        } catch (_) { /* ignore */ }
        try {
            localStorage.removeItem(PENDING_JOB_KEY);
        } catch (_) { /* ignore */ }
        if (!raw) return null;
        try {
            const job = typeof raw === 'string' ? JSON.parse(raw) : raw;
            if (job && job.type && Date.now() - (job.ts || 0) < 90000) {
                return job;
            }
        } catch (_) { /* ignore */ }
        return null;
    }

    function createEmptyApp(appName = '', packageName = '') {
        return {
            id: uid(),
            appName,
            packageName,
            storeUrl: '',
            isLiveOnStore: false,
            targetAdsForChildren: false,
            androidAppId: '',
            iosAppId: '',
            adUnits: [
                createUnit('Banner_Main', 'Banner', 'Banner'),
                createUnit('Interstitial_Main', 'Interstitial', 'Interstitial'),
                createUnit('Rewarded_Main', 'Rewarded', 'Rewarded', 'Reward', 1)
            ],
            updatedAt: new Date().toISOString()
        };
    }

    function createUnit(adName = '', adType = 'Banner', adPlacement = '', rewardItemName = '', rewardAmount = 0) {
        const reward = isRewardType(adType);
        return {
            uid: uid(),
            adName: adName || `${adType}_Unit`,
            adType,
            adPlacement: adPlacement || adType,
            androidAdId: '',
            iosAdId: '',
            rewardItemName: reward ? (rewardItemName || 'Reward') : '',
            rewardAmount: reward ? (Number(rewardAmount) > 0 ? Number(rewardAmount) : 1) : 0,
            statusAndroid: 'pending',
            statusIos: 'pending'
        };
    }

    function getActiveApp() {
        let app = state.apps.find((a) => a.id === state.activeAppId);
        if (!app) {
            if (state.apps.length === 0) {
                app = createEmptyApp('My Game', 'com.company.mygame');
                state.apps.push(app);
            } else {
                app = state.apps[0];
            }
            state.activeAppId = app.id;
        }
        return app;
    }

    function getPlatform() {
        return state.ui.platform === 'ios' ? 'ios' : 'android';
    }

    function getUnitIdForPlatform(unit, platform) {
        return platform === 'ios' ? (unit.iosAdId || '') : (unit.androidAdId || '');
    }

    function setUnitIdForPlatform(unit, platform, adId) {
        if (platform === 'ios') {
            unit.iosAdId = adId;
            unit.statusIos = adId ? 'done' : 'pending';
        } else {
            unit.androidAdId = adId;
            unit.statusAndroid = adId ? 'done' : 'pending';
        }
    }

    function getUnitStatusForPlatform(unit, platform) {
        const id = getUnitIdForPlatform(unit, platform);
        if (id) return 'done';
        return platform === 'ios' ? (unit.statusIos || 'pending') : (unit.statusAndroid || 'pending');
    }

    function setUnitStatusForPlatform(unit, platform, status) {
        if (platform === 'ios') unit.statusIos = status;
        else unit.statusAndroid = status;
    }

    function buildExportJson(app) {
        const hasUrl = Boolean((app.storeUrl || '').trim());
        return {
            schemaVersion: 1,
            network: 'GoogleAds',
            exportedAt: new Date().toISOString(),
            app: {
                appName: (app.appName || '').trim(),
                packageName: (app.packageName || '').trim(),
                storeUrl: (app.storeUrl || '').trim(),
                isLiveOnStore: hasUrl || Boolean(app.isLiveOnStore),
                targetAdsForChildren: Boolean(app.targetAdsForChildren),
                androidAppId: (app.androidAppId || '').trim(),
                iosAppId: (app.iosAppId || '').trim()
            },
            adUnits: (app.adUnits || []).map((u) => {
                const reward = isRewardType(u.adType);
                const amount = reward ? Math.max(1, parseInt(u.rewardAmount, 10) || 1) : 0;
                return {
                    adName: (u.adName || '').trim() || `${u.adType}_Unit`,
                    adType: u.adType || 'Banner',
                    adPlacement: (u.adPlacement || '').trim() || u.adType || 'Banner',
                    androidAdId: (u.androidAdId || '').trim(),
                    iosAdId: (u.iosAdId || '').trim(),
                    rewardItemName: reward ? ((u.rewardItemName || '').trim() || 'Reward') : '',
                    rewardAmount: amount
                };
            })
        };
    }

    function importAppJsonString(jsonText) {
        const parsed = JSON.parse(jsonText);
        if (!parsed || typeof parsed !== 'object' || !parsed.app) {
            throw new Error('Invalid MultipleAds JSON: missing "app" object.');
        }

        const incomingName = (parsed.app.appName || '').trim() || 'Imported App';
        const incomingPkg = (parsed.app.packageName || '').trim();
        let target = state.apps.find(
            (a) =>
                (incomingPkg && a.packageName && a.packageName.toLowerCase() === incomingPkg.toLowerCase()) ||
                (a.appName && a.appName.toLowerCase() === incomingName.toLowerCase())
        );

        if (!target) {
            target = createEmptyApp(incomingName, incomingPkg);
            target.adUnits = [];
            state.apps.push(target);
        }

        target.appName = incomingName;
        target.packageName = incomingPkg || target.packageName;
        target.storeUrl = parsed.app.storeUrl || target.storeUrl || '';
        target.isLiveOnStore = Boolean(parsed.app.isLiveOnStore || target.storeUrl);
        if (typeof parsed.app.targetAdsForChildren === 'boolean') {
            target.targetAdsForChildren = parsed.app.targetAdsForChildren;
        }
        if (parsed.app.androidAppId) target.androidAppId = parsed.app.androidAppId.trim();
        if (parsed.app.iosAppId) target.iosAppId = parsed.app.iosAppId.trim();

        if (Array.isArray(parsed.adUnits)) {
            for (const rawUnit of parsed.adUnits) {
                if (!rawUnit) continue;
                const adType = AD_TYPES.some((t) => t.value === rawUnit.adType) ? rawUnit.adType : 'Banner';
                const adName = (rawUnit.adName || '').trim() || `${adType}_Unit`;
                const adPlacement = (rawUnit.adPlacement || '').trim() || adType;

                let existing = target.adUnits.find(
                    (u) =>
                        u.adType === adType &&
                        (u.adPlacement.toLowerCase() === adPlacement.toLowerCase() ||
                            u.adName.toLowerCase() === adName.toLowerCase())
                );
                if (!existing) {
                    existing = createUnit(adName, adType, adPlacement, rawUnit.rewardItemName, rawUnit.rewardAmount);
                    target.adUnits.push(existing);
                } else {
                    existing.adName = adName;
                    existing.adPlacement = adPlacement;
                    if (isRewardType(adType)) {
                        if (rawUnit.rewardItemName) existing.rewardItemName = rawUnit.rewardItemName;
                        if (Number(rawUnit.rewardAmount) > 0) existing.rewardAmount = Number(rawUnit.rewardAmount);
                    }
                }
                if (rawUnit.androidAdId) setUnitIdForPlatform(existing, 'android', rawUnit.androidAdId.trim());
                if (rawUnit.iosAdId) setUnitIdForPlatform(existing, 'ios', rawUnit.iosAdId.trim());
            }
        }

        target.updatedAt = new Date().toISOString();
        state.activeAppId = target.id;
        saveStore();
        return target;
    }

    // -------------------------------------------------------------------------
    // Automation State & Logging
    // -------------------------------------------------------------------------
    let state = loadStore();
    const runner = {
        status: 'idle', // idle | running | paused
        stopRequested: false,
        pausePromiseResolver: null,
        pauseReason: '',
        log: 'Ready. Open AdMob Apps or Ad Units page to begin.'
    };

    function setLog(msg, statusOverride) {
        runner.log = msg;
        if (statusOverride) runner.status = statusOverride;
        updateFooterUI();
    }

    async function checkPauseOrStop() {
        if (runner.stopRequested) {
            throw new Error('__STOPPED__');
        }
        if (runner.status === 'paused') {
            await new Promise((resolve) => {
                runner.pausePromiseResolver = resolve;
            });
            if (runner.stopRequested) {
                throw new Error('__STOPPED__');
            }
        }
    }

    function pauseRunner(reason) {
        runner.status = 'paused';
        runner.pauseReason = reason || 'Paused by user.';
        setLog(`Paused: ${runner.pauseReason}`, 'paused');
        renderAll();
    }

    function resumeRunner() {
        if (runner.status !== 'paused') return;
        runner.status = 'running';
        runner.pauseReason = '';
        setLog('Resuming...', 'running');
        if (runner.pausePromiseResolver) {
            const fn = runner.pausePromiseResolver;
            runner.pausePromiseResolver = null;
            fn();
        }
        renderAll();
    }

    function stopRunner() {
        runner.stopRequested = true;
        if (runner.pausePromiseResolver) {
            const fn = runner.pausePromiseResolver;
            runner.pausePromiseResolver = null;
            fn();
        }
        runner.status = 'idle';
        runner.pauseReason = '';
        setLog('Stopped.', 'idle');
        renderAll();
    }

    // -------------------------------------------------------------------------
    // Resilient AdMob DOM Helpers (Ignores our Shadow Host)
    // -------------------------------------------------------------------------
    let shadowHostEl = null;

    function isOwnNode(el) {
        return !el || (shadowHostEl && (el === shadowHostEl || shadowHostEl.contains(el)));
    }

    function isVisible(el) {
        if (!el || isOwnNode(el)) return false;
        const style = window.getComputedStyle(el);
        if (!style || style.display === 'none' || style.visibility === 'hidden' || style.opacity === '0') {
            return false;
        }
        const rect = el.getBoundingClientRect();
        return rect.width > 0 && rect.height > 0;
    }

    function normText(el) {
        return (el && (el.innerText || el.textContent) ? (el.innerText || el.textContent) : '')
            .replace(/\s+/g, ' ')
            .trim();
    }

    function normLabelText(el) {
        if (!el) return '';
        const clone = el.cloneNode(true);
        clone.querySelectorAll('material-icon, mat-icon, .material-icons, .google-material-icons, svg, [aria-hidden="true"]').forEach((n) => n.remove());
        return (clone.textContent || '').replace(/\s+/g, ' ').trim() || normText(el);
    }

    function queryVisible(selector, root = document) {
        return Array.from(root.querySelectorAll(selector)).filter(isVisible);
    }

    function isButtonDisabled(el) {
        if (!el) return true;
        if (el.disabled) return true;
        const ariaDisabled = el.getAttribute('aria-disabled');
        if (ariaDisabled === 'true') return true;
        if (el.classList && (el.classList.contains('is-disabled') || el.classList.contains('disabled'))) return true;
        return false;
    }

    function clickElement(el) {
        if (!el) return false;
        el.scrollIntoView({ behavior: 'instant', block: 'center' });
        const rect = el.getBoundingClientRect();
        const cx = rect.left + rect.width / 2;
        const cy = rect.top + rect.height / 2;
        try {
            el.dispatchEvent(new PointerEvent('pointerover', { bubbles: true, cancelable: true, clientX: cx, clientY: cy }));
            el.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));
        } catch (_) { /* PointerEvent fallback */ }
        el.dispatchEvent(new MouseEvent('mouseover', { bubbles: true, cancelable: true, clientX: cx, clientY: cy }));
        el.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));
        if (typeof el.focus === 'function') el.focus();
        el.click();
        try {
            el.dispatchEvent(new PointerEvent('pointerup', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));
        } catch (_) { /* ignore */ }
        el.dispatchEvent(new MouseEvent('mouseup', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));
        return true;
    }

    function setAngularInput(input, value) {
        if (!input) return false;
        input.scrollIntoView({ behavior: 'instant', block: 'center' });
        input.focus();

        const proto = input.tagName === 'TEXTAREA' ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
        const descriptor = Object.getOwnPropertyDescriptor(proto, 'value');
        const strVal = String(value ?? '');
        if (descriptor && descriptor.set) {
            descriptor.set.call(input, strVal);
        } else {
            input.value = strVal;
        }

        input.dispatchEvent(new Event('input', { bubbles: true, composed: true }));
        input.dispatchEvent(new Event('change', { bubbles: true, composed: true }));
        input.dispatchEvent(new KeyboardEvent('keyup', { bubbles: true, key: 'a' }));
        input.blur();
        return true;
    }

    async function waitFor(predicate, timeoutMs = 15000, pollMs = 300) {
        const start = Date.now();
        while (Date.now() - start < timeoutMs) {
            await checkPauseOrStop();
            const res = predicate();
            if (res) return res;
            await sleep(pollMs);
        }
        return null;
    }

    function findButtonByText(patterns, root = document) {
        const regexList = (Array.isArray(patterns) ? patterns : [patterns]).map((p) =>
            p instanceof RegExp ? p : new RegExp('^' + p.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + '$', 'i')
        );
        const candidates = queryVisible('button, material-button, a[role="button"], [role="button"], a', root);
        for (const rx of regexList) {
            const match = candidates.find((el) => {
                if (isButtonDisabled(el)) return false;
                const txt = normLabelText(el);
                const rawTxt = normText(el);
                const aria = (el.getAttribute('aria-label') || '').trim();
                return rx.test(txt) || rx.test(rawTxt) || (aria && rx.test(aria));
            });
            if (match) return match;
        }
        return null;
    }

    function findRadioByText(patterns, root = document) {
        const regexList = (Array.isArray(patterns) ? patterns : [patterns]).map((p) =>
            p instanceof RegExp ? p : new RegExp(p.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'), 'i')
        );
        const primaryRadios = queryVisible(
            'material-radio, [role="radio"], mat-radio-button, mat-mdc-radio-button, input[type="radio"]',
            root
        );
        const fallbackLabels = queryVisible('label', root);
        const searchGroups = [primaryRadios, fallbackLabels];

        for (const group of searchGroups) {
            for (const rx of regexList) {
                const match = group.find((el) => {
                    const txt = normLabelText(el);
                    const rawTxt = normText(el);
                    const aria = (el.getAttribute('aria-label') || '').trim();
                    return rx.test(txt) || rx.test(rawTxt) || (aria && rx.test(aria));
                });
                if (match) return match;
            }
        }
        return null;
    }

    function isRadioChecked(el) {
        if (!el) return false;
        const radioHost = el.closest('material-radio, [role="radio"], mat-radio-button, mat-mdc-radio-button') || el;
        if (radioHost.getAttribute('aria-checked') === 'true') return true;
        if (radioHost.checked === true) return true;
        if (radioHost.classList) {
            for (const cls of ['checked', 'is-checked', 'mat-radio-checked', 'mat-mdc-radio-checked']) {
                if (radioHost.classList.contains(cls)) return true;
            }
        }
        const inner = radioHost.querySelector('[aria-checked="true"], input[type="radio"]:checked');
        return Boolean(inner);
    }

    async function selectRadioVerified(patterns, root = document) {
        const radio = await waitFor(() => findRadioByText(patterns, root), 10000);
        if (!radio) return false;
        if (isRadioChecked(radio)) return true;

        const targets = [
            radio,
            radio.querySelector('input[type="radio"]'),
            radio.querySelector('[role="radio"]'),
            radio.querySelector('.icon-container, .mdc-radio, .radio-container'),
            radio.querySelector('.content, label, span')
        ].filter(Boolean);

        for (const target of targets) {
            clickElement(target);
            await sleep(180);
            if (isRadioChecked(radio)) return true;
        }

        // Keyboard space fallback for ARIA radio controls
        try {
            radio.focus();
            radio.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', code: 'Space', keyCode: 32, bubbles: true }));
            radio.dispatchEvent(new KeyboardEvent('keyup', { key: ' ', code: 'Space', keyCode: 32, bubbles: true }));
            await sleep(180);
        } catch (_) { /* ignore */ }
        return isRadioChecked(radio);
    }

    function findInputByHint(patterns, typeFilter = null, root = document) {
        const regexList = (Array.isArray(patterns) ? patterns : [patterns]).map((p) =>
            p instanceof RegExp ? p : new RegExp(p.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'), 'i')
        );
        const inputs = queryVisible('input, textarea', root).filter((inp) => {
            if (inp.disabled || inp.readOnly) return false;
            const t = (inp.type || 'text').toLowerCase();
            if (t === 'hidden' || t === 'checkbox' || t === 'radio' || t === 'file') return false;
            if (typeFilter && t !== typeFilter) return false;
            return true;
        });

        for (const rx of regexList) {
            const match = inputs.find((inp) => {
                const aria = inp.getAttribute('aria-label') || '';
                const placeholder = inp.getAttribute('placeholder') || '';
                const name = inp.getAttribute('name') || '';
                let labelText = '';
                const labelledBy = inp.getAttribute('aria-labelledby');
                if (labelledBy) {
                    const lbl = document.getElementById(labelledBy);
                    if (lbl) labelText = normText(lbl);
                }
                const wrapper = inp.closest('material-input, mat-form-field, .mat-mdc-form-field, .input-container, label, .form-field, [class*="input"]');
                const wrapperText = wrapper ? normText(wrapper).slice(0, 120) : '';
                return (
                    rx.test(aria) ||
                    rx.test(placeholder) ||
                    rx.test(name) ||
                    rx.test(labelText) ||
                    rx.test(wrapperText)
                );
            });
            if (match) return match;
        }
        return null;
    }

    function getCleanPageText() {
        // Clone-free extraction excluding our shadow host (which is in a shadow root anyway, so document.body.innerText excludes shadow content)
        return (document.body && document.body.innerText) ? document.body.innerText : '';
    }

    function extractAllAppIds(text) {
        const found = new Set();
        if (!text) return [];
        APP_ID_REGEX.lastIndex = 0;
        let m;
        while ((m = APP_ID_REGEX.exec(text)) !== null) {
            if (m[1] !== GOOGLE_TEST_PUB_ID) {
                found.add(m[0]);
            }
        }
        return Array.from(found);
    }

    function extractAllAdUnitIds(text) {
        const found = new Set();
        if (!text) return [];
        AD_UNIT_ID_REGEX.lastIndex = 0;
        let m;
        while ((m = AD_UNIT_ID_REGEX.exec(text)) !== null) {
            if (m[1] !== GOOGLE_TEST_PUB_ID) {
                found.add(m[0]);
            }
        }
        return Array.from(found);
    }

    // -------------------------------------------------------------------------
    // AdMob Page Scraping (Grab App ID & Scrape Existing Ad Units Table)
    // -------------------------------------------------------------------------
    function grabAppIdFromPage() {
        const app = getActiveApp();
        const platform = getPlatform();
        const ids = extractAllAppIds(getCleanPageText());
        if (ids.length === 0) {
            setLog('No AdMob App ID found on this page.');
            return null;
        }
        const captured = ids[ids.length - 1];
        if (platform === 'ios') app.iosAppId = captured;
        else app.androidAppId = captured;
        app.updatedAt = new Date().toISOString();
        saveStore();
        copyText(captured);
        setLog(`Captured ${platform === 'ios' ? 'iOS' : 'Android'} App ID and copied to clipboard.`);
        renderAll();
        return captured;
    }

    function inferFormatFromText(text) {
        const t = (text || '').toLowerCase();
        if (t.includes('rewarded interstitial')) return 'RewardedInterstitial';
        if (t.includes('app open')) return 'AppOpen';
        if (t.includes('rewarded')) return 'Rewarded';
        if (t.includes('interstitial')) return 'Interstitial';
        if (t.includes('banner')) return 'Banner';
        return null;
    }

    function isIdAlreadyAssigned(app, adId, platform) {
        return app.adUnits.some((u) => getUnitIdForPlatform(u, platform) === adId);
    }

    function autoAssignFromPage(options = {}) {
        const silent = Boolean(options.silent);
        const app = getActiveApp();
        const platform = getPlatform();
        const platformLabel = platform === 'ios' ? 'iOS' : 'Android';
        const pageText = getCleanPageText();

        let appIdAssigned = false;
        let added = 0;
        let updated = 0;

        // 1. Auto-assign App ID if missing for current platform
        const appIds = extractAllAppIds(pageText);
        if (appIds.length > 0) {
            const currentAppId = platform === 'ios' ? app.iosAppId : app.androidAppId;
            if (!currentAppId) {
                const capturedAppId = appIds[appIds.length - 1];
                if (platform === 'ios') app.iosAppId = capturedAppId;
                else app.androidAppId = capturedAppId;
                appIdAssigned = true;
                copyText(capturedAppId);
            }
        }

        // 2. Scan table rows for Ad Unit IDs
        const rows = queryVisible('tr, [role="row"], ess-particle-table-row, material-list-item');
        for (const row of rows) {
            const text = normText(row);
            const unitIds = extractAllAdUnitIds(text);
            if (unitIds.length === 0) continue;

            const adId = unitIds[0];
            if (isIdAlreadyAssigned(app, adId, platform)) continue;

            const adType = inferFormatFromText(text) || 'Banner';
            const firstLink = row.querySelector('a');
            let adName = firstLink ? normText(firstLink) : '';
            if (!adName || adName.includes('ca-app-pub-')) {
                const cells = Array.from(row.querySelectorAll('td, [role="cell"], [role="gridcell"]'));
                if (cells.length > 0) {
                    adName = normText(cells[0]).replace(adId, '').trim();
                }
            }
            if (!adName) adName = `${adType}_${adId.slice(-4)}`;

            // Match by exact name+type, or if only 1 pending unit of that type exists, auto-assign to it
            let unit = app.adUnits.find(
                (u) => !getUnitIdForPlatform(u, platform) && u.adType === adType && u.adName.toLowerCase() === adName.toLowerCase()
            );
            if (!unit) {
                const pendingOfType = app.adUnits.filter((u) => !getUnitIdForPlatform(u, platform) && u.adType === adType);
                if (pendingOfType.length === 1) {
                    unit = pendingOfType[0];
                }
            }

            if (unit) {
                setUnitIdForPlatform(unit, platform, adId);
                updated++;
            } else if (!silent) {
                unit = createUnit(adName, adType, adName);
                setUnitIdForPlatform(unit, platform, adId);
                app.adUnits.push(unit);
                added++;
            }
        }

        // 3. Confirmation screen / card fallback: single new Ad Unit ID on page
        const pageUnitIds = extractAllAdUnitIds(pageText).filter((id) => !isIdAlreadyAssigned(app, id, platform));
        if (pageUnitIds.length === 1) {
            const newId = pageUnitIds[0];
            const lowerPage = pageText.toLowerCase();
            const pendingUnits = app.adUnits.filter((u) => !getUnitIdForPlatform(u, platform));
            const target =
                pendingUnits.find((u) => u.adName && lowerPage.includes(u.adName.toLowerCase())) ||
                (pendingUnits.length === 1 ? pendingUnits[0] : null);
            if (target) {
                setUnitIdForPlatform(target, platform, newId);
                updated++;
                copyText(newId);
            }
        }

        if (appIdAssigned || added > 0 || updated > 0) {
            app.updatedAt = new Date().toISOString();
            saveStore();
            const parts = [];
            if (appIdAssigned) parts.push(`${platformLabel} App ID`);
            if (updated > 0) parts.push(`${updated} unit(s) assigned`);
            if (added > 0) parts.push(`${added} unit(s) added`);
            setLog(`Auto-assigned: ${parts.join(', ')}.`);
            renderAll();
        } else if (!silent) {
            setLog(`No unassigned ${platformLabel} IDs found on this page.`);
        }
        return appIdAssigned || added > 0 || updated > 0;
    }

    function scrapeAdUnitsFromPage() {
        return autoAssignFromPage({ silent: false });
    }

    // -------------------------------------------------------------------------
    // Automated AdMob App Creation Flow (Auto-Clicker)
    // -------------------------------------------------------------------------
    async function runCreateApp(options = {}) {
        const chainUnits = Boolean(options.chainUnits);
        const resumed = Boolean(options.resumed);
        if (runner.status === 'running' && !resumed) return;

        const app = getActiveApp();
        const platform = getPlatform();
        const platformLabel = platform === 'ios' ? 'iOS' : 'Android';
        const appName = (app.appName || '').trim();
        const storeUrl = (app.storeUrl || '').trim();
        const pkg = (app.packageName || '').trim();

        if (!appName && !storeUrl) {
            setLog('Enter an app name or store URL first.');
            return;
        }

        runner.stopRequested = false;
        runner.status = 'running';
        renderAll();

        try {
            const beforeAppIds = new Set(extractAllAppIds(getCleanPageText()));

            // Step 1: Ensure we are on Add App wizard (persist pending job in case AdMob triggers a page reload)
            const onCreateAppPage = () =>
                location.href.includes('/apps/create') ||
                Boolean(findRadioByText([/^android$/i, /^ios$/i]));

            if (!onCreateAppPage()) {
                setLog('Opening Add App wizard...');
                savePendingJob({ type: 'createApp', appId: app.id, platform, chainUnits });

                const spaLink = document.querySelector('a[href*="/apps/create"]');
                const addAppBtn = findButtonByText([/^add app$/i, /add your first app/i]) || (isVisible(spaLink) ? spaLink : null);

                if (addAppBtn) {
                    clickElement(addAppBtn);
                } else {
                    location.href = location.origin + '/v2/apps/create';
                }

                const ready = await waitFor(onCreateAppPage, 15000);
                if (!ready) {
                    pauseRunner('Open Apps -> Add app in AdMob, then click Resume.');
                    await checkPauseOrStop();
                }
            }

            // Arrived on wizard: clear reload recovery token
            consumePendingJob();
            await sleep(500);
            await checkPauseOrStop();

            // Step 2: Select Platform (Android / iOS) with verified state check
            setLog(`Selecting platform: ${platformLabel}...`);
            const platOk = await selectRadioVerified(platform === 'ios' ? /^ios$/i : /^android$/i);
            if (!platOk) {
                pauseRunner(`Select "${platformLabel}" in AdMob, then click Resume.`);
                await checkPauseOrStop();
            }

            // Step 3: Is the app listed on a supported app store?
            const isLive = Boolean(storeUrl);
            setLog(isLive ? 'Selecting "Yes" (listed on store)...' : 'Selecting "No" (non-live app)...');
            const storeOk = await selectRadioVerified(
                isLive ? [/yes.*supported app store/i, /^yes\b/i] : [/^no$/i, /\bno\b/i]
            );
            if (!storeOk) {
                pauseRunner(`Select "${isLive ? 'Yes' : 'No'}" for app store listing, then click Resume.`);
                await checkPauseOrStop();
            }

            // Step 4: Wait for Continue button to become enabled and click it
            const continueBtn = await waitFor(() => findButtonByText([/^continue$/i]), 8000);
            if (!continueBtn) {
                pauseRunner('Click Continue in AdMob, then click Resume.');
                await checkPauseOrStop();
            } else {
                clickElement(continueBtn);
                await sleep(800);
            }
            await checkPauseOrStop();

            if (isLive) {
                setLog(`Searching store for "${storeUrl || pkg}"...`);
                const searchInput = await waitFor(
                    () => findInputByHint([/search/i, /app name/i, /store url/i, /developer/i, /app id/i]) || queryVisible('input[type="text"], input:not([type])')[0],
                    10000
                );
                if (searchInput) {
                    setAngularInput(searchInput, storeUrl || pkg || appName);
                    await sleep(400);
                    const searchBtn = findButtonByText([/^search$/i]);
                    if (searchBtn) clickElement(searchBtn);
                }

                pauseRunner('Select your app from search results and finish "Add app", then click Resume.');
                await checkPauseOrStop();
            } else {
                setLog(`Entering app name "${appName}"...`);
                const nameInput = await waitFor(
                    () => findInputByHint([/app name/i, /name/i]) || queryVisible('input[type="text"], input:not([type])')[0],
                    10000
                );
                if (!nameInput) {
                    pauseRunner('Enter the App Name and click Add app, then click Resume.');
                    await checkPauseOrStop();
                } else {
                    setAngularInput(nameInput, appName);
                    await sleep(500);

                    const addBtn = await waitFor(() => findButtonByText([/^add app$/i, /^continue$/i]), 8000);
                    if (addBtn) {
                        setLog('Creating app...');
                        clickElement(addBtn);
                    } else {
                        pauseRunner('Click "Add app" in AdMob, then click Resume.');
                        await checkPauseOrStop();
                    }
                }
            }

            // Step 5: Capture & auto-assign generated App ID
            setLog('Waiting for App ID...');
            const newAppId = await waitFor(() => {
                const current = extractAllAppIds(getCleanPageText());
                return current.find((id) => !beforeAppIds.has(id)) || current[0] || null;
            }, 20000, 400);

            if (newAppId) {
                if (platform === 'ios') app.iosAppId = newAppId;
                else app.androidAppId = newAppId;
                app.isLiveOnStore = isLive;
                app.updatedAt = new Date().toISOString();
                saveStore();
                copyText(newAppId);
                setLog(`App created. ${platformLabel} App ID assigned: ${newAppId}`);
                renderAll();
            } else {
                setLog('App ID was not detected automatically. Click Grab once visible.', chainUnits ? 'running' : 'idle');
            }

            // Step 6: Optionally chain directly into batch Ad Unit creation
            if (chainUnits) {
                const pendingUnits = app.adUnits.filter((u) => !getUnitIdForPlatform(u, platform));
                if (pendingUnits.length > 0) {
                    setLog('Moving to Ad Units creation...');
                    state.ui.activeTab = 'units';
                    saveStore();
                    renderAll();

                    await sleep(500);
                    const nextUnitBtn = await waitFor(
                        () => findButtonByText([/next:\s*create ad unit/i, /^create ad unit$/i, /^add ad unit$/i, /^done$/i]),
                        8000
                    );
                    if (nextUnitBtn) {
                        clickElement(nextUnitBtn);
                        await sleep(900);
                    }
                    await runCreateAllAdUnits({ internalChain: true });
                    return;
                }
            } else {
                const doneBtn = findButtonByText([/^done$/i]);
                if (doneBtn) clickElement(doneBtn);
            }

            runner.status = 'idle';
        } catch (err) {
            if (err && err.message !== '__STOPPED__') {
                setLog(`Error creating app: ${err.message}`, 'idle');
            }
        } finally {
            if (runner.status !== 'idle') runner.status = 'idle';
            renderAll();
        }
    }

    // -------------------------------------------------------------------------
    // Automated Batch Ad Unit Creation Flow
    // -------------------------------------------------------------------------
    function findFormatSelectButton(adType) {
        const meta = AD_TYPES.find((t) => t.value === adType);
        const targetHeading = meta ? meta.admobHeading : adType.toLowerCase();

        // Find headings/titles matching the exact format name so "Rewarded" does not match "Rewarded interstitial"
        const allTextNodes = queryVisible('h1, h2, h3, h4, .title, .card-title, .format-title, [class*="title"], [class*="header"], div, span');
        const exactMatches = allTextNodes.filter((el) => {
            const txt = normLabelText(el).toLowerCase();
            return txt === targetHeading;
        });

        for (const headingEl of exactMatches) {
            // Walk up to find the card container that has a single "Select" button
            let container = headingEl.parentElement;
            for (let depth = 0; depth < 6 && container; depth++) {
                const selectBtns = queryVisible('button, material-button, [role="button"]', container).filter(
                    (b) => !isButtonDisabled(b) && /^select$/i.test(normLabelText(b))
                );
                if (selectBtns.length === 1) {
                    return selectBtns[0];
                }
                if (selectBtns.length > 1) break; // went too far up
                container = container.parentElement;
            }
        }

        // Fallback: aria-label on button mentioning format
        const allButtons = queryVisible('button, material-button, [role="button"]');
        return (
            allButtons.find((b) => {
                if (isButtonDisabled(b)) return false;
                const aria = (b.getAttribute('aria-label') || '').toLowerCase();
                if (!aria.includes('select')) return false;
                if (targetHeading === 'rewarded') {
                    return aria.includes('rewarded') && !aria.includes('interstitial');
                }
                return aria.includes(targetHeading);
            }) || null
        );
    }

    async function runCreateAllAdUnits(options = {}) {
        const internalChain = Boolean(options.internalChain);
        if (runner.status === 'running' && !internalChain) return;
        const app = getActiveApp();
        const platform = getPlatform();
        const pending = app.adUnits.filter((u) => !getUnitIdForPlatform(u, platform));

        if (pending.length === 0) {
            setLog(`All ${app.adUnits.length} ad units already have ${platform === 'ios' ? 'iOS' : 'Android'} IDs.`, 'idle');
            return;
        }

        runner.stopRequested = false;
        runner.status = 'running';
        renderAll();

        try {
            let processed = 0;
            for (const unit of pending) {
                await checkPauseOrStop();
                processed++;
                setUnitStatusForPlatform(unit, platform, 'creating');
                renderAll();

                const knownIds = new Set(extractAllAdUnitIds(getCleanPageText()));
                app.adUnits.forEach((u) => {
                    if (u.androidAdId) knownIds.add(u.androidAdId);
                    if (u.iosAdId) knownIds.add(u.iosAdId);
                });

                setLog(`[${processed}/${pending.length}] Starting "${unit.adName}" (${unit.adType})...`);

                // Step 1: Reach Ad Format Selection screen
                let selectFormatBtn = findFormatSelectButton(unit.adType);
                if (!selectFormatBtn) {
                    const triggerBtn = findButtonByText([
                        /^create another ad unit$/i,
                        /^add ad unit$/i,
                        /^get started$/i
                    ]);
                    if (triggerBtn) {
                        clickElement(triggerBtn);
                        await sleep(700);
                    }
                    selectFormatBtn = await waitFor(() => findFormatSelectButton(unit.adType), 10000);
                }

                if (!selectFormatBtn) {
                    pauseRunner(`Open the "Add ad unit" format selection screen for "${unit.adName}", then click Resume.`);
                    await checkPauseOrStop();
                    selectFormatBtn = await waitFor(() => findFormatSelectButton(unit.adType), 8000);
                }

                if (selectFormatBtn) {
                    setLog(`[${processed}/${pending.length}] Selecting format: ${unit.adType}...`);
                    clickElement(selectFormatBtn);
                    await sleep(800);
                }
                await checkPauseOrStop();

                // Step 2: Fill Ad Unit Name
                setLog(`[${processed}/${pending.length}] Entering name "${unit.adName}"...`);
                const nameInput = await waitFor(
                    () =>
                        findInputByHint([/ad unit name/i, /enter ad unit name/i, /name/i]) ||
                        queryVisible('input[type="text"], input:not([type])')[0],
                    10000
                );
                if (!nameInput) {
                    setUnitStatusForPlatform(unit, platform, 'error');
                    pauseRunner(`Could not find Ad Unit Name input for "${unit.adName}". Fill it manually and click Resume.`);
                    await checkPauseOrStop();
                } else {
                    setAngularInput(nameInput, unit.adName);
                    await sleep(400);
                }

                // Step 3: If Rewarded or RewardedInterstitial, fill Reward Amount & Reward Item
                if (isRewardType(unit.adType)) {
                    const rewardAmount = Math.max(1, parseInt(unit.rewardAmount, 10) || 1);
                    const rewardName = (unit.rewardItemName || 'Reward').trim() || 'Reward';
                    setLog(`[${processed}/${pending.length}] Setting reward: ${rewardName} x ${rewardAmount}...`);

                    const amountInput = findInputByHint([/reward amount/i, /amount/i], null);
                    const itemInput = findInputByHint([/reward item/i, /item/i], null);

                    if (amountInput) {
                        setAngularInput(amountInput, String(rewardAmount));
                        await sleep(250);
                    }
                    if (itemInput) {
                        setAngularInput(itemInput, rewardName);
                        await sleep(250);
                    }
                }

                await checkPauseOrStop();

                // Step 4: Click "Create ad unit"
                const createBtn = await waitFor(() => findButtonByText([/^create ad unit$/i]), 8000);
                if (!createBtn) {
                    pauseRunner(`Click "Create ad unit" for "${unit.adName}", then click Resume.`);
                    await checkPauseOrStop();
                } else {
                    setLog(`[${processed}/${pending.length}] Creating "${unit.adName}"...`);
                    clickElement(createBtn);
                }

                // Step 5: Wait for newly generated Ad Unit ID (ca-app-pub-XXXXXXXXXXXXXXXX/YYYYYYYYYY)
                setLog(`[${processed}/${pending.length}] Waiting for Ad Unit ID...`);
                const capturedId = await waitFor(() => {
                    const currentIds = extractAllAdUnitIds(getCleanPageText());
                    return currentIds.find((id) => !knownIds.has(id)) || null;
                }, 18000, 350);

                if (capturedId) {
                    setUnitIdForPlatform(unit, platform, capturedId);
                    app.updatedAt = new Date().toISOString();
                    saveStore();
                    copyText(capturedId);
                    setLog(`[${processed}/${pending.length}] Saved ${unit.adName}: ${capturedId}`);
                    renderAll();
                } else {
                    setUnitStatusForPlatform(unit, platform, 'error');
                    renderAll();
                    pauseRunner(`Could not auto-detect Ad Unit ID for "${unit.adName}". Grab it or click Resume.`);
                    await checkPauseOrStop();
                }

                await sleep(600);

                // Step 6: Advance to next unit or click Done
                const isLast = processed >= pending.length;
                if (!isLast) {
                    const anotherBtn = await waitFor(
                        () => findButtonByText([/^create another ad unit$/i, /^add ad unit$/i]),
                        8000
                    );
                    if (anotherBtn) {
                        clickElement(anotherBtn);
                        await sleep(800);
                    }
                } else {
                    const doneBtn = findButtonByText([/^done$/i]);
                    if (doneBtn) {
                        clickElement(doneBtn);
                    }
                }
            }

            setLog(`Finished batch: ${pending.length} ${platform === 'ios' ? 'iOS' : 'Android'} ad unit(s) processed.`, 'idle');
        } catch (err) {
            if (err && err.message !== '__STOPPED__') {
                setLog(`Batch error: ${err.message}`, 'idle');
            }
        } finally {
            if (runner.status !== 'idle') runner.status = 'idle';
            renderAll();
        }
    }

    // -------------------------------------------------------------------------
    // Shadow DOM UI Construction
    // -------------------------------------------------------------------------
    const STYLES = `
        :host {
            all: initial;
            font-family: "Google Sans", Roboto, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif;
            color: #202124;
            font-size: 13px;
            line-height: 1.45;
            -webkit-font-smoothing: antialiased;
        }
        * { box-sizing: border-box; }
        .pill {
            position: fixed;
            right: 24px;
            bottom: 24px;
            z-index: 2147483647;
            background: #ffffff;
            color: #202124;
            border: 1px solid #dadce0;
            border-radius: 24px;
            padding: 9px 16px;
            font-family: inherit;
            font-weight: 500;
            font-size: 13px;
            cursor: pointer;
            box-shadow: 0 2px 8px rgba(60, 64, 67, 0.16), 0 1px 2px rgba(60, 64, 67, 0.12);
            display: inline-flex;
            align-items: center;
            gap: 8px;
            transition: box-shadow 0.15s ease, background 0.15s ease;
        }
        .pill:hover {
            background: #f8f9fa;
            box-shadow: 0 4px 12px rgba(60, 64, 67, 0.22);
        }
        .pill-count {
            color: #5f6368;
            font-size: 12px;
            font-weight: 400;
        }
        .status-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            display: inline-block;
            flex-shrink: 0;
            background: #9aa0a6;
        }
        .status-dot.running { background: #1a73e8; }
        .status-dot.paused { background: #e37400; }
        .status-dot.done { background: #1e8e3e; }
        .panel {
            position: fixed;
            right: 24px;
            bottom: 24px;
            width: 440px;
            max-width: calc(100vw - 32px);
            max-height: calc(100vh - 48px);
            z-index: 2147483647;
            background: #ffffff;
            border: 1px solid #dadce0;
            border-radius: 12px;
            box-shadow: 0 8px 28px rgba(60, 64, 67, 0.22), 0 1px 3px rgba(60, 64, 67, 0.12);
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }
        .header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 12px 16px;
            background: #ffffff;
            border-bottom: 1px solid #e8eaed;
            cursor: move;
            user-select: none;
        }
        .header-left { display: flex; align-items: center; gap: 10px; min-width: 0; }
        .title { font-weight: 500; font-size: 14px; color: #202124; letter-spacing: -0.01em; white-space: nowrap; }
        .header-right { display: flex; align-items: center; gap: 8px; }
        .app-select {
            max-width: 148px;
            background: #f8f9fa;
            color: #202124;
            border: 1px solid #dadce0;
            border-radius: 6px;
            padding: 5px 8px;
            font-size: 12px;
            font-family: inherit;
        }
        .icon-btn {
            background: transparent;
            color: #5f6368;
            border: 1px solid transparent;
            border-radius: 6px;
            width: 28px;
            height: 28px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            cursor: pointer;
            font-size: 15px;
            line-height: 1;
        }
        .icon-btn:hover { background: #f1f3f4; color: #202124; }
        .tabs {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            background: #ffffff;
            border-bottom: 1px solid #e8eaed;
            padding: 0 8px;
        }
        .tab {
            background: transparent;
            border: none;
            border-bottom: 2px solid transparent;
            color: #5f6368;
            padding: 10px 8px;
            font-family: inherit;
            font-size: 12.5px;
            font-weight: 500;
            cursor: pointer;
            transition: color 0.15s ease, background 0.15s ease;
        }
        .tab:hover { color: #202124; background: #f8f9fa; }
        .tab.active { color: #1a73e8; border-bottom-color: #1a73e8; }
        .body {
            padding: 16px;
            overflow-y: auto;
            flex: 1;
            display: flex;
            flex-direction: column;
            gap: 14px;
            background: #ffffff;
        }
        .field { display: flex; flex-direction: column; gap: 5px; }
        .row { display: flex; align-items: center; gap: 8px; }
        .row-between { display: flex; align-items: center; justify-content: space-between; gap: 8px; }
        .grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
        label.lbl { font-size: 12px; font-weight: 500; color: #3c4043; }
        .hint { font-size: 11.5px; color: #5f6368; line-height: 1.4; }
        input[type="text"], input[type="number"], select, textarea {
            width: 100%;
            height: 34px;
            background: #ffffff;
            color: #202124;
            border: 1px solid #dadce0;
            border-radius: 6px;
            padding: 0 10px;
            font-size: 13px;
            font-family: inherit;
            outline: none;
            transition: border-color 0.15s ease;
        }
        input:focus, select:focus, textarea:focus { border-color: #1a73e8; box-shadow: 0 0 0 1px #1a73e8; }
        .seg {
            display: grid;
            grid-template-columns: 1fr 1fr;
            background: #f1f3f4;
            border-radius: 8px;
            padding: 3px;
            gap: 3px;
        }
        .seg button {
            background: transparent;
            border: none;
            color: #5f6368;
            padding: 6px 10px;
            border-radius: 6px;
            font-family: inherit;
            font-weight: 500;
            font-size: 12.5px;
            cursor: pointer;
        }
        .seg button.active {
            background: #ffffff;
            color: #202124;
            box-shadow: 0 1px 2px rgba(60, 64, 67, 0.15);
        }
        .checkbox-row {
            display: flex;
            align-items: flex-start;
            gap: 10px;
            padding: 10px 12px;
            background: #f8f9fa;
            border: 1px solid #e8eaed;
            border-radius: 8px;
            cursor: pointer;
            user-select: none;
        }
        .checkbox-row input { width: 16px; height: 16px; margin-top: 2px; accent-color: #1a73e8; flex-shrink: 0; }
        .btn {
            background: #ffffff;
            color: #3c4043;
            border: 1px solid #dadce0;
            border-radius: 6px;
            height: 34px;
            padding: 0 12px;
            font-family: inherit;
            font-size: 12.5px;
            font-weight: 500;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 6px;
            white-space: nowrap;
            transition: background 0.15s ease, border-color 0.15s ease;
        }
        .btn:hover { background: #f8f9fa; border-color: #c6c9ce; }
        .btn:disabled { opacity: 0.48; cursor: not-allowed; }
        .btn-primary { background: #1a73e8; border-color: #1a73e8; color: #ffffff; }
        .btn-primary:hover { background: #1765cc; border-color: #1765cc; }
        .btn-warn { background: #fef7e0; border-color: #f9ab00; color: #b06000; }
        .btn-warn:hover { background: #feefc3; }
        .btn-danger { background: #ffffff; border-color: #dadce0; color: #c5221f; }
        .btn-danger:hover { background: #fce8e6; border-color: #f6aea9; }
        .btn-sm { height: 28px; padding: 0 10px; font-size: 12px; }
        .btn-ghost { background: transparent; border-color: transparent; color: #5f6368; }
        .btn-ghost:hover { background: #f1f3f4; color: #202124; border-color: transparent; }
        .badge {
            font-size: 11px;
            font-weight: 500;
            padding: 2px 8px;
            border-radius: 12px;
            white-space: nowrap;
            display: inline-flex;
            align-items: center;
            gap: 5px;
        }
        .badge-idle { background: #f1f3f4; color: #5f6368; }
        .badge-running { background: #e8f0fe; color: #1967d2; }
        .badge-paused { background: #fef7e0; color: #b06000; }
        .badge-done { background: #e6f4ea; color: #137333; }
        .badge-error { background: #fce8e6; color: #c5221f; }
        .card {
            background: #f8f9fa;
            border: 1px solid #e8eaed;
            border-radius: 8px;
            padding: 12px;
            display: flex;
            flex-direction: column;
            gap: 10px;
        }
        .card-title { font-weight: 500; font-size: 13px; color: #202124; }
        .id-box {
            font-family: "Roboto Mono", ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
            font-size: 11.5px;
            background: #ffffff;
            border: 1px solid #dadce0;
            border-radius: 6px;
            padding: 6px 9px;
            color: #137333;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
            flex: 1;
        }
        .id-box.empty { color: #80868b; font-family: inherit; }
        pre.json-view {
            margin: 0;
            background: #f8f9fa;
            border: 1px solid #dadce0;
            border-radius: 8px;
            padding: 12px;
            font-family: "Roboto Mono", ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
            font-size: 11.5px;
            line-height: 1.45;
            color: #202124;
            max-height: 230px;
            overflow: auto;
            white-space: pre;
        }
        .pause-banner {
            background: #fef7e0;
            border: 1px solid #f6d57f;
            border-radius: 8px;
            padding: 10px 12px;
            color: #5f370e;
            font-size: 12.5px;
            display: flex;
            flex-direction: column;
            gap: 8px;
        }
        .summary-grid {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 8px;
        }
        .summary-cell {
            background: #f8f9fa;
            border: 1px solid #e8eaed;
            border-radius: 8px;
            padding: 8px 10px;
            display: flex;
            flex-direction: column;
            gap: 2px;
        }
        .summary-label { font-size: 11px; color: #5f6368; }
        .summary-value { font-size: 12.5px; font-weight: 500; color: #202124; }
        .footer {
            padding: 9px 16px;
            background: #f8f9fa;
            border-top: 1px solid #e8eaed;
            font-size: 11.5px;
            color: #5f6368;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .footer-log {
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
            flex: 1;
        }
        .divider { height: 1px; background: #e8eaed; }
    `;

    let shadowRoot = null;
    let footerLogEl = null;
    let statusBadgeEl = null;
    let cachedStyleEl = null;

    function updateFooterUI() {
        if (footerLogEl) {
            footerLogEl.textContent = runner.log;
            footerLogEl.title = runner.log;
        }
        if (statusBadgeEl) {
            statusBadgeEl.className = 'badge badge-' + runner.status;
            statusBadgeEl.textContent =
                runner.status === 'running' ? 'Running' : runner.status === 'paused' ? 'Paused' : 'Ready';
        }
    }

    function h(tag, props, ...children) {
        const node = document.createElement(tag);
        if (props) {
            for (const [key, val] of Object.entries(props)) {
                if (val === undefined || val === null || val === false) continue;
                if (key === 'className') {
                    node.className = val;
                } else if (key === 'style' && typeof val === 'string') {
                    node.setAttribute('style', val);
                } else if (key === 'style' && typeof val === 'object') {
                    Object.assign(node.style, val);
                } else if (key.startsWith('on') && typeof val === 'function') {
                    node.addEventListener(key.slice(2).toLowerCase(), val);
                } else if (key === 'checked' || key === 'disabled' || key === 'selected' || key === 'readOnly') {
                    node[key] = Boolean(val);
                } else if (key === 'value') {
                    node.value = val;
                } else {
                    node.setAttribute(key, val === true ? '' : String(val));
                }
            }
        }
        for (const child of children.flat(Infinity)) {
            if (child === undefined || child === null || child === false) continue;
            node.appendChild(typeof child === 'string' || typeof child === 'number'
                ? document.createTextNode(String(child))
                : child);
        }
        return node;
    }

    function getStyleElement() {
        if (!cachedStyleEl) {
            cachedStyleEl = document.createElement('style');
            cachedStyleEl.textContent = STYLES;
        }
        return cachedStyleEl;
    }

    function formatUnitStatusLabel(status) {
        if (status === 'done') return 'Captured';
        if (status === 'creating') return 'Creating';
        if (status === 'error') return 'Needs review';
        return 'Pending';
    }

    function unitBadgeClass(status) {
        if (status === 'done') return 'badge-done';
        if (status === 'creating') return 'badge-running';
        if (status === 'error') return 'badge-error';
        return 'badge-idle';
    }

    function renderAll() {
        if (!shadowRoot) return;
        const app = getActiveApp();
        const platform = getPlatform();
        const platformLabel = platform === 'ios' ? 'iOS' : 'Android';

        if (state.ui.collapsed) {
            const pill = h(
                'button',
                {
                    className: 'pill',
                    id: 'expand-btn',
                    title: 'Open AdMob Batch',
                    onClick: () => {
                        state.ui.collapsed = false;
                        saveStore();
                        renderAll();
                    }
                },
                h('span', { className: 'status-dot ' + runner.status }),
                'AdMob Batch',
                h(
                    'span',
                    { className: 'pill-count' },
                    runner.status === 'running' ? 'Running' : `${app.adUnits.length} units`
                )
            );
            shadowRoot.replaceChildren(getStyleElement(), pill);
            footerLogEl = null;
            statusBadgeEl = null;
            return;
        }

        const pendingCount = app.adUnits.filter((u) => !getUnitIdForPlatform(u, platform)).length;
        const doneCount = app.adUnits.length - pendingCount;
        const currentAppId = platform === 'ios' ? (app.iosAppId || '') : (app.androidAppId || '');
        const bodyChildren = [];

        if (runner.status === 'paused') {
            bodyChildren.push(
                h(
                    'div',
                    { className: 'pause-banner' },
                    h('div', null, h('strong', null, 'Action needed: '), runner.pauseReason),
                    h(
                        'div',
                        { className: 'row' },
                        h('button', { className: 'btn btn-primary btn-sm', onClick: resumeRunner }, 'Resume'),
                        h('button', { className: 'btn btn-danger btn-sm', onClick: stopRunner }, 'Stop')
                    )
                )
            );
        }

        const setPlat = (p) => {
            state.ui.platform = p;
            saveStore();
            renderAll();
        };

        if (state.ui.activeTab === 'app') {
            bodyChildren.push(
                h(
                    'div',
                    { className: 'field' },
                    h('label', { className: 'lbl' }, 'Platform'),
                    h(
                        'div',
                        { className: 'seg' },
                        h('button', { className: platform === 'android' ? 'active' : '', onClick: () => setPlat('android') }, 'Android'),
                        h('button', { className: platform === 'ios' ? 'active' : '', onClick: () => setPlat('ios') }, 'iOS')
                    )
                ),
                h(
                    'div',
                    { className: 'grid-2' },
                    h(
                        'div',
                        { className: 'field' },
                        h('label', { className: 'lbl' }, 'App Name'),
                        h('input', {
                            type: 'text',
                            placeholder: 'My Awesome Game',
                            value: app.appName || '',
                            onInput: (e) => {
                                app.appName = e.target.value;
                                app.updatedAt = new Date().toISOString();
                                saveStore();
                            }
                        })
                    ),
                    h(
                        'div',
                        { className: 'field' },
                        h('label', { className: 'lbl' }, 'Package / Bundle ID'),
                        h('input', {
                            type: 'text',
                            placeholder: 'com.studio.game',
                            value: app.packageName || '',
                            onInput: (e) => {
                                app.packageName = e.target.value;
                                app.updatedAt = new Date().toISOString();
                                saveStore();
                            }
                        })
                    )
                ),
                h(
                    'div',
                    { className: 'field' },
                    h('label', { className: 'lbl' }, 'Store URL'),
                    h('input', {
                        type: 'text',
                        placeholder: 'https://play.google.com/store/apps/details?id=...',
                        value: app.storeUrl || '',
                        onInput: (e) => {
                            app.storeUrl = e.target.value;
                            app.isLiveOnStore = Boolean(e.target.value.trim());
                            app.updatedAt = new Date().toISOString();
                            saveStore();
                        }
                    }),
                    h('span', { className: 'hint' }, 'Optional. Leave blank if the app is not live on a store yet.')
                ),
                h(
                    'label',
                    { className: 'checkbox-row' },
                    h('input', {
                        type: 'checkbox',
                        checked: Boolean(app.targetAdsForChildren),
                        onChange: (e) => {
                            app.targetAdsForChildren = Boolean(e.target.checked);
                            app.updatedAt = new Date().toISOString();
                            saveStore();
                        }
                    }),
                    h(
                        'div',
                        null,
                        h('div', { style: 'font-weight:500;color:#202124;' }, 'Child-directed treatment (COPPA)'),
                        h('div', { className: 'hint' }, 'Marks this app as child-directed in the exported configuration.')
                    )
                ),
                h('div', { className: 'divider' }),
                h(
                    'div',
                    { className: 'field' },
                    h('label', { className: 'lbl' }, `${platformLabel} App ID`),
                    h(
                        'div',
                        { className: 'row' },
                        h('input', {
                            type: 'text',
                            placeholder: 'ca-app-pub-xxxxxxxxxxxxxxxx~yyyyyyyyyy',
                            value: currentAppId,
                            onInput: (e) => {
                                if (platform === 'ios') app.iosAppId = e.target.value.trim();
                                else app.androidAppId = e.target.value.trim();
                                app.updatedAt = new Date().toISOString();
                                saveStore();
                            }
                        }),
                        h(
                            'button',
                            {
                                className: 'btn btn-sm',
                                title: 'Copy App ID',
                                onClick: () => {
                                    const val = platform === 'ios' ? app.iosAppId : app.androidAppId;
                                    if (val) {
                                        copyText(val);
                                        setLog(`Copied ${platformLabel} App ID: ${val}`);
                                    } else {
                                        setLog('No App ID to copy yet.');
                                    }
                                }
                            },
                            'Copy'
                        ),
                        h(
                            'button',
                            {
                                className: 'btn btn-sm',
                                title: 'Capture App ID from the current page',
                                onClick: grabAppIdFromPage
                            },
                            'Grab'
                        )
                    )
                ),
                h(
                    'label',
                    { className: 'checkbox-row' },
                    h('input', {
                        type: 'checkbox',
                        checked: state.ui.autoAssign !== false,
                        onChange: (e) => {
                            state.ui.autoAssign = Boolean(e.target.checked);
                            saveStore();
                        }
                    }),
                    h(
                        'div',
                        null,
                        h('div', { style: 'font-weight:500;color:#202124;' }, 'Auto-assign IDs from page'),
                        h('div', { className: 'hint' }, 'Automatically captures new App IDs and Ad Unit IDs as they appear.')
                    )
                ),
                h(
                    'div',
                    { className: 'row' },
                    h(
                        'button',
                        {
                            className: 'btn btn-primary',
                            style: 'flex:1;',
                            disabled: runner.status === 'running',
                            onClick: () => runCreateApp({ chainUnits: true })
                        },
                        pendingCount > 0 ? `Auto-Create App & ${pendingCount} Units` : `Auto-Create ${platformLabel} App`
                    ),
                    pendingCount > 0
                        ? h(
                              'button',
                              {
                                  className: 'btn',
                                  disabled: runner.status === 'running',
                                  onClick: () => runCreateApp({ chainUnits: false })
                              },
                              'App Only'
                          )
                        : null,
                    runner.status === 'running'
                        ? [
                              h('button', { className: 'btn btn-warn', onClick: () => pauseRunner('Paused by user.') }, 'Pause'),
                              h('button', { className: 'btn btn-danger', onClick: stopRunner }, 'Stop')
                          ]
                        : null
                )
            );
        } else if (state.ui.activeTab === 'units') {
            bodyChildren.push(
                h(
                    'div',
                    { className: 'row-between' },
                    h(
                        'div',
                        { className: 'seg', style: 'width:152px;' },
                        h('button', { className: platform === 'android' ? 'active' : '', onClick: () => setPlat('android') }, 'Android'),
                        h('button', { className: platform === 'ios' ? 'active' : '', onClick: () => setPlat('ios') }, 'iOS')
                    ),
                    h('span', { className: 'hint' }, `${doneCount} of ${app.adUnits.length} captured`)
                ),
                h(
                    'div',
                    { className: 'row', style: 'flex-wrap:wrap;' },
                    h(
                        'button',
                        {
                            className: 'btn btn-sm',
                            onClick: () => {
                                app.adUnits.push(createUnit(`Banner_${app.adUnits.length + 1}`, 'Banner', `Banner_${app.adUnits.length + 1}`));
                                app.updatedAt = new Date().toISOString();
                                saveStore();
                                renderAll();
                            }
                        },
                        'Add Unit'
                    ),
                    h(
                        'button',
                        {
                            className: 'btn btn-sm',
                            onClick: () => {
                                app.adUnits.push(
                                    createUnit('Banner_Main', 'Banner', 'Banner'),
                                    createUnit('Interstitial_Main', 'Interstitial', 'Interstitial'),
                                    createUnit('Rewarded_Main', 'Rewarded', 'Rewarded', 'Reward', 1)
                                );
                                app.updatedAt = new Date().toISOString();
                                saveStore();
                                renderAll();
                            }
                        },
                        'Add Starter Pack'
                    ),
                    h(
                        'button',
                        {
                            className: 'btn btn-sm',
                            title: 'Match and assign visible App ID and Ad Unit IDs from this page',
                            onClick: () => autoAssignFromPage({ silent: false })
                        },
                        'Auto-Assign Page'
                    )
                )
            );

            if (app.adUnits.length === 0) {
                bodyChildren.push(
                    h(
                        'div',
                        { className: 'hint', style: 'text-align:center;padding:24px 0;' },
                        'No ad units queued. Use Add Unit or Add Starter Pack above.'
                    )
                );
            } else {
                app.adUnits.forEach((u, idx) => {
                    const status = getUnitStatusForPlatform(u, platform);
                    const capturedId = getUnitIdForPlatform(u, platform);

                    const typeSelect = h(
                        'select',
                        {
                            onChange: (e) => {
                                u.adType = e.target.value;
                                if (isRewardType(u.adType)) {
                                    if (!u.rewardItemName) u.rewardItemName = 'Reward';
                                    if (!u.rewardAmount || u.rewardAmount < 1) u.rewardAmount = 1;
                                }
                                app.updatedAt = new Date().toISOString();
                                saveStore();
                                renderAll();
                            }
                        },
                        AD_TYPES.map((t) =>
                            h('option', { value: t.value, selected: u.adType === t.value }, t.label)
                        )
                    );

                    const cardChildren = [
                        h(
                            'div',
                            { className: 'row-between' },
                            h(
                                'div',
                                { className: 'row' },
                                h('span', { className: 'card-title' }, `${idx + 1}. ${u.adName || u.adType}`),
                                h('span', { className: 'badge ' + unitBadgeClass(status) }, formatUnitStatusLabel(status))
                            ),
                            h(
                                'div',
                                { className: 'row' },
                                h(
                                    'button',
                                    {
                                        className: 'btn btn-ghost btn-sm',
                                        title: 'Duplicate unit',
                                        onClick: () => {
                                            const copy = createUnit(
                                                u.adName + '_Copy',
                                                u.adType,
                                                u.adPlacement + '_Copy',
                                                u.rewardItemName,
                                                u.rewardAmount
                                            );
                                            app.adUnits.splice(idx + 1, 0, copy);
                                            app.updatedAt = new Date().toISOString();
                                            saveStore();
                                            renderAll();
                                        }
                                    },
                                    'Duplicate'
                                ),
                                h(
                                    'button',
                                    {
                                        className: 'btn btn-ghost btn-sm',
                                        title: 'Remove unit',
                                        onClick: () => {
                                            app.adUnits.splice(idx, 1);
                                            app.updatedAt = new Date().toISOString();
                                            saveStore();
                                            renderAll();
                                        }
                                    },
                                    'Remove'
                                )
                            )
                        ),
                        h(
                            'div',
                            { className: 'grid-2' },
                            h('div', { className: 'field' }, h('label', { className: 'lbl' }, 'Format'), typeSelect),
                            h(
                                'div',
                                { className: 'field' },
                                h('label', { className: 'lbl' }, 'Placement'),
                                h('input', {
                                    type: 'text',
                                    placeholder: 'LevelEnd',
                                    value: u.adPlacement || '',
                                    onInput: (e) => {
                                        u.adPlacement = e.target.value;
                                        app.updatedAt = new Date().toISOString();
                                        saveStore();
                                    }
                                })
                            )
                        ),
                        h(
                            'div',
                            { className: 'field' },
                            h('label', { className: 'lbl' }, 'Ad Unit Name'),
                            h('input', {
                                type: 'text',
                                placeholder: 'Banner_Main',
                                value: u.adName || '',
                                onInput: (e) => {
                                    u.adName = e.target.value;
                                    app.updatedAt = new Date().toISOString();
                                    saveStore();
                                }
                            })
                        )
                    ];

                    if (isRewardType(u.adType)) {
                        cardChildren.push(
                            h(
                                'div',
                                { className: 'grid-2' },
                                h(
                                    'div',
                                    { className: 'field' },
                                    h('label', { className: 'lbl' }, 'Reward Name'),
                                    h('input', {
                                        type: 'text',
                                        placeholder: 'Coins',
                                        value: u.rewardItemName || '',
                                        onInput: (e) => {
                                            u.rewardItemName = e.target.value;
                                            app.updatedAt = new Date().toISOString();
                                            saveStore();
                                        }
                                    })
                                ),
                                h(
                                    'div',
                                    { className: 'field' },
                                    h('label', { className: 'lbl' }, 'Count'),
                                    h('input', {
                                        type: 'number',
                                        min: '1',
                                        value: u.rewardAmount || 1,
                                        onInput: (e) => {
                                            u.rewardAmount = Math.max(1, parseInt(e.target.value, 10) || 1);
                                            app.updatedAt = new Date().toISOString();
                                            saveStore();
                                        }
                                    })
                                )
                            )
                        );
                    }

                    cardChildren.push(
                        h(
                            'div',
                            { className: 'row' },
                            h(
                                'div',
                                {
                                    className: 'id-box' + (capturedId ? '' : ' empty'),
                                    title: capturedId || 'Captured automatically after creation'
                                },
                                capturedId || 'ID will be captured automatically after creation'
                            ),
                            capturedId
                                ? [
                                      h(
                                          'button',
                                          {
                                              className: 'btn btn-sm',
                                              onClick: () => {
                                                  copyText(capturedId);
                                                  setLog(`Copied ${u.adName}: ${capturedId}`);
                                              }
                                          },
                                          'Copy'
                                      ),
                                      h(
                                          'button',
                                          {
                                              className: 'btn btn-sm',
                                              title: 'Clear ID',
                                              onClick: () => {
                                                  setUnitIdForPlatform(u, platform, '');
                                                  app.updatedAt = new Date().toISOString();
                                                  saveStore();
                                                  renderAll();
                                              }
                                          },
                                          'Clear'
                                      )
                                  ]
                                : null
                        )
                    );

                    bodyChildren.push(h('div', { className: 'card' }, cardChildren));
                });
            }

            bodyChildren.push(
                h(
                    'div',
                    { className: 'row' },
                    h(
                        'button',
                        {
                            className: 'btn btn-primary',
                            style: 'flex:1;',
                            disabled: runner.status === 'running',
                            onClick: runCreateAllAdUnits
                        },
                        `Create Pending Units (${pendingCount})`
                    ),
                    runner.status === 'running'
                        ? [
                              h('button', { className: 'btn btn-warn', onClick: () => pauseRunner('Paused by user.') }, 'Pause'),
                              h('button', { className: 'btn btn-danger', onClick: stopRunner }, 'Stop')
                          ]
                        : runner.status === 'paused'
                        ? [
                              h('button', { className: 'btn btn-primary', onClick: resumeRunner }, 'Resume'),
                              h('button', { className: 'btn btn-danger', onClick: stopRunner }, 'Stop')
                          ]
                        : null
                )
            );
        } else {
            const exportedStr = JSON.stringify(buildExportJson(app), null, 2);
            bodyChildren.push(
                h(
                    'div',
                    { className: 'row-between' },
                    h('span', { className: 'lbl' }, `Saved Apps (${state.apps.length})`),
                    h(
                        'div',
                        { className: 'row' },
                        h(
                            'button',
                            {
                                className: 'btn btn-sm',
                                onClick: () => {
                                    const created = createEmptyApp(`New App ${state.apps.length + 1}`, '');
                                    state.apps.push(created);
                                    state.activeAppId = created.id;
                                    state.ui.activeTab = 'app';
                                    saveStore();
                                    setLog('Created new app profile.');
                                    renderAll();
                                }
                            },
                            'New App'
                        ),
                        h(
                            'button',
                            {
                                className: 'btn btn-sm',
                                onClick: () => {
                                    const pasted = window.prompt('Paste MultipleAds per-App JSON:');
                                    if (!pasted) return;
                                    try {
                                        const imported = importAppJsonString(pasted);
                                        setLog(`Imported "${imported.appName}" (${imported.adUnits.length} units).`);
                                        renderAll();
                                    } catch (err) {
                                        setLog(`Import failed: ${err.message}`);
                                    }
                                }
                            },
                            'Import JSON'
                        )
                    )
                ),
                h(
                    'div',
                    { className: 'summary-grid' },
                    h(
                        'div',
                        { className: 'summary-cell' },
                        h('span', { className: 'summary-label' }, 'Android App ID'),
                        h('span', { className: 'summary-value' }, app.androidAppId ? 'Captured' : 'Not set')
                    ),
                    h(
                        'div',
                        { className: 'summary-cell' },
                        h('span', { className: 'summary-label' }, 'iOS App ID'),
                        h('span', { className: 'summary-value' }, app.iosAppId ? 'Captured' : 'Not set')
                    ),
                    h(
                        'div',
                        { className: 'summary-cell' },
                        h('span', { className: 'summary-label' }, 'Child-Directed (COPPA)'),
                        h('span', { className: 'summary-value' }, app.targetAdsForChildren ? 'Enabled' : 'Disabled')
                    ),
                    h(
                        'div',
                        { className: 'summary-cell' },
                        h('span', { className: 'summary-label' }, 'Ad Units'),
                        h('span', { className: 'summary-value' }, `${app.adUnits.length} configured`)
                    )
                ),
                h('pre', { className: 'json-view' }, exportedStr),
                h(
                    'div',
                    { className: 'row' },
                    h(
                        'button',
                        {
                            className: 'btn btn-primary',
                            style: 'flex:1;',
                            onClick: () => {
                                copyText(JSON.stringify(buildExportJson(app), null, 2));
                                setLog(`Copied JSON for "${app.appName || app.packageName || 'App'}" to clipboard.`);
                            }
                        },
                        'Copy JSON'
                    ),
                    h(
                        'button',
                        {
                            className: 'btn',
                            style: 'flex:1;',
                            onClick: () => {
                                const str = JSON.stringify(buildExportJson(app), null, 2);
                                const safeName = (app.packageName || app.appName || 'admob_app')
                                    .trim()
                                    .replace(/[^a-zA-Z0-9._-]+/g, '_');
                                const filename = `${safeName}.admob.json`;
                                const blob = new Blob([str], { type: 'application/json' });
                                const url = URL.createObjectURL(blob);
                                const a = document.createElement('a');
                                a.href = url;
                                a.download = filename;
                                document.body.appendChild(a);
                                a.click();
                                a.remove();
                                URL.revokeObjectURL(url);
                                setLog(`Downloaded ${filename}`);
                            }
                        },
                        'Download .json'
                    ),
                    h(
                        'button',
                        {
                            className: 'btn btn-danger',
                            title: 'Delete saved app',
                            onClick: () => {
                                if (!window.confirm(`Delete saved app "${app.appName || app.packageName || 'Untitled'}"?`)) {
                                    return;
                                }
                                state.apps = state.apps.filter((a) => a.id !== app.id);
                                if (state.apps.length === 0) {
                                    state.apps.push(createEmptyApp('My Game', 'com.company.mygame'));
                                }
                                state.activeAppId = state.apps[0].id;
                                saveStore();
                                setLog('Deleted saved app profile.');
                                renderAll();
                            }
                        },
                        'Delete'
                    )
                )
            );
        }

        const appSelect = h(
            'select',
            {
                className: 'app-select',
                title: 'Switch saved app',
                onChange: (e) => {
                    state.activeAppId = e.target.value;
                    saveStore();
                    renderAll();
                }
            },
            state.apps.map((a) =>
                h('option', { value: a.id, selected: a.id === app.id }, a.appName || a.packageName || 'Untitled App')
            )
        );

        statusBadgeEl = h(
            'span',
            { className: 'badge badge-' + runner.status },
            runner.status === 'running' ? 'Running' : runner.status === 'paused' ? 'Paused' : 'Ready'
        );

        footerLogEl = h('span', { className: 'footer-log', title: runner.log }, runner.log);

        const panel = h('div', { className: 'panel', id: 'panel' });

        const dragHeader = h(
            'div',
            {
                className: 'header',
                onMousedown: (e) => {
                    if (e.target.closest('select, button')) return;
                    const rect = panel.getBoundingClientRect();
                    const offsetX = e.clientX - rect.left;
                    const offsetY = e.clientY - rect.top;
                    const onMove = (ev) => {
                        const left = Math.max(8, Math.min(window.innerWidth - rect.width - 8, ev.clientX - offsetX));
                        const top = Math.max(8, Math.min(window.innerHeight - 60, ev.clientY - offsetY));
                        panel.style.left = left + 'px';
                        panel.style.top = top + 'px';
                        panel.style.right = 'auto';
                        panel.style.bottom = 'auto';
                        state.ui.left = left;
                        state.ui.top = top;
                    };
                    const onUp = () => {
                        window.removeEventListener('mousemove', onMove);
                        window.removeEventListener('mouseup', onUp);
                        saveStore();
                    };
                    window.addEventListener('mousemove', onMove);
                    window.addEventListener('mouseup', onUp);
                }
            },
            h('div', { className: 'header-left' }, h('span', { className: 'title' }, 'AdMob Batch'), statusBadgeEl),
            h(
                'div',
                { className: 'header-right' },
                appSelect,
                h(
                    'button',
                    {
                        className: 'icon-btn',
                        title: 'Minimize',
                        onClick: () => {
                            state.ui.collapsed = true;
                            saveStore();
                            renderAll();
                        }
                    },
                    '–'
                )
            )
        );

        if (state.ui.left != null && state.ui.top != null) {
            panel.style.left = state.ui.left + 'px';
            panel.style.top = state.ui.top + 'px';
            panel.style.right = 'auto';
            panel.style.bottom = 'auto';
        }

        const makeTabBtn = (tabKey, label) =>
            h(
                'button',
                {
                    className: 'tab' + (state.ui.activeTab === tabKey ? ' active' : ''),
                    onClick: () => {
                        state.ui.activeTab = tabKey;
                        saveStore();
                        renderAll();
                    }
                },
                label
            );

        panel.append(
            dragHeader,
            h(
                'div',
                { className: 'tabs' },
                makeTabBtn('app', 'App Setup'),
                makeTabBtn('units', `Ad Units (${app.adUnits.length})`),
                makeTabBtn('json', 'JSON Export')
            ),
            h('div', { className: 'body' }, bodyChildren),
            h('div', { className: 'footer' }, footerLogEl)
        );

        shadowRoot.replaceChildren(getStyleElement(), panel);
    }

    function resumePendingJobIfAny() {
        const job = consumePendingJob();
        if (!job) return;
        if (job.appId) state.activeAppId = job.appId;
        if (job.platform) state.ui.platform = job.platform;
        saveStore();
        renderAll();

        if (job.type === 'createApp') {
            setTimeout(() => runCreateApp({ chainUnits: Boolean(job.chainUnits), resumed: true }), 450);
        } else if (job.type === 'createUnits') {
            setTimeout(() => runCreateAllAdUnits({ internalChain: true }), 450);
        }
    }

    function mount() {
        if (!document.body) return;
        const existing = document.getElementById('multipleads-admob-batch-host');
        if (existing) {
            shadowHostEl = existing;
            return;
        }
        shadowHostEl = document.createElement('div');
        shadowHostEl.id = 'multipleads-admob-batch-host';
        shadowRoot = shadowHostEl.attachShadow({ mode: 'open' });
        document.body.appendChild(shadowHostEl);
        renderAll();
        resumePendingJobIfAny();
    }

    function ensureMounted() {
        if (document.body && !document.getElementById('multipleads-admob-batch-host')) {
            if (shadowHostEl) {
                document.body.appendChild(shadowHostEl);
            } else {
                mount();
            }
        }
    }

    function startHostObserver() {
        let autoAssignTimer = null;
        const hostObserver = new MutationObserver(() => {
            if (document.body && shadowHostEl && !shadowHostEl.isConnected) {
                document.body.appendChild(shadowHostEl);
            }
            if (state.ui.autoAssign !== false && runner.status === 'idle') {
                clearTimeout(autoAssignTimer);
                autoAssignTimer = setTimeout(() => {
                    if (runner.status === 'idle' && state.ui.autoAssign !== false) {
                        autoAssignFromPage({ silent: true });
                    }
                }, 800);
            }
        });
        if (document.documentElement) {
            hostObserver.observe(document.documentElement, { childList: true, subtree: false });
        }
        if (document.body) {
            hostObserver.observe(document.body, { childList: true, subtree: true });
        }
    }

    if (document.body) {
        mount();
        startHostObserver();
    } else {
        window.addEventListener(
            'DOMContentLoaded',
            () => {
                mount();
                startHostObserver();
            },
            { once: true }
        );
    }
    window.addEventListener('load', ensureMounted, { once: true });
})();
