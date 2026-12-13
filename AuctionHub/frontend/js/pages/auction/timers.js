let clockOffsetMs = 0;
let countdownTimer = null;
let finalizingTimer = null;
let nextChangeTimer = null;
let scheduledStartTimer = null;

export function syncClockOffset(serverTimeIso) {
  if (!serverTimeIso) {
    return;
  }
  const serverMs = new Date(serverTimeIso).getTime();
  if (!Number.isNaN(serverMs)) {
    clockOffsetMs = serverMs - Date.now();
  }
}

export function getAdjustedNowMs() {
  return Date.now() + clockOffsetMs;
}

export function stopScheduledStartTimer() {
  if (scheduledStartTimer) {
    clearTimeout(scheduledStartTimer);
    scheduledStartTimer = null;
  }
}

export function stopNextChangeTimer() {
  if (nextChangeTimer) {
    clearTimeout(nextChangeTimer);
    nextChangeTimer = null;
  }
}

export function stopFinalizingPoll() {
  if (finalizingTimer) {
    clearTimeout(finalizingTimer);
    finalizingTimer = null;
  }
}

function stopCountdownTicker() {
  if (countdownTimer) {
    clearInterval(countdownTimer);
    countdownTimer = null;
  }
}

export function stopAllAuctionTimers() {
  stopScheduledStartTimer();
  stopNextChangeTimer();
  stopFinalizingPoll();
  stopCountdownTicker();
}

function getNextDescendingChangeMs(auction) {
  if (auction?.nextPriceChangeAt) {
    const parsed = new Date(auction.nextPriceChangeAt).getTime();
    if (!Number.isNaN(parsed)) {
      return parsed;
    }
  }

  const stepSeconds = Number(auction?.pricing?.stepSeconds);
  const startMs = auction?.startAt ? new Date(auction.startAt).getTime() : NaN;
  const floorCents = auction?.pricing?.floorPriceCents;
  const currentCents = auction?.currentPriceCents;

  if (
    Number.isFinite(stepSeconds) &&
    stepSeconds > 0 &&
    !Number.isNaN(startMs) &&
    typeof currentCents === 'number' &&
    typeof floorCents === 'number' &&
    currentCents > floorCents
  ) {
    const serverNowMs = getAdjustedNowMs();
    const elapsedSec = Math.max(0, Math.floor((serverNowMs - startMs) / 1000));
    const nextStepIndex = Math.floor(elapsedSec / stepSeconds) + 1;
    return startMs + nextStepIndex * stepSeconds * 1000;
  }

  return null;
}

export function scheduleStartRefresh(auction, onDue) {
  stopScheduledStartTimer();

  if (!auction || auction.state !== 'SCHEDULED' || !auction.startAt) {
    return;
  }

  const startServerMs = new Date(auction.startAt).getTime();
  if (Number.isNaN(startServerMs)) {
    return;
  }

  const startLocalMs = startServerMs - clockOffsetMs + 250;
  const delayMs = Math.max(250, startLocalMs - Date.now());

  scheduledStartTimer = setTimeout(async () => {
    try {
      await onDue();
    } catch (err) {
      // Next load or SSE event will retry
    }
  }, delayMs);
}

export function scheduleNextChangeRefresh(auction, onDue) {
  stopNextChangeTimer();

  if (!auction || auction.type !== 'DESCENDING' || auction.state !== 'ACTIVE') {
    return;
  }

  const nextServerMs = getNextDescendingChangeMs(auction);
  if (!nextServerMs) {
    return;
  }

  const nextLocalMs = nextServerMs - clockOffsetMs + 200;
  const delayMs = Math.max(250, nextLocalMs - Date.now());

  nextChangeTimer = setTimeout(async () => {
    try {
      await onDue();
    } catch (err) {
      // Next load or SSE event will retry
    }
  }, delayMs);
}

export function startFinalizingPoll(onDue) {
  stopFinalizingPoll();
  finalizingTimer = setTimeout(async () => {
    try {
      await onDue();
    } catch (err) {
      // Next poll will retry if still pending
    }
  }, 3000);
}

export function startCountdownTicker(onTick) {
  stopCountdownTicker();
  countdownTimer = setInterval(onTick, 1000);
}
