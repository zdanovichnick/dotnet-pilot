const video = document.querySelector('.hero-video');
const motionPreference = window.matchMedia('(prefers-reduced-motion: reduce)');
const fadeSeconds = 0.5;
const replayDelay = 100;

let fadeFrame = 0;
let replayTimer = 0;

function stopFade() {
  cancelAnimationFrame(fadeFrame);
  fadeFrame = 0;
}

function updateOpacity() {
  fadeFrame = 0;
  const elapsed = video.currentTime;
  const remaining = Number.isFinite(video.duration) ? video.duration - elapsed : fadeSeconds;
  const opacity = Math.min(1, elapsed / fadeSeconds, remaining / fadeSeconds);
  video.style.opacity = Math.max(0, opacity);

  if (!video.paused && !video.ended) {
    fadeFrame = requestAnimationFrame(updateOpacity);
  }
}

function showStillFrame() {
  if (video.readyState >= HTMLMediaElement.HAVE_CURRENT_DATA) {
    video.style.opacity = '1';
  }
}

function playVideo() {
  video.play().catch(() => {
    if (video.paused) showStillFrame();
  });
}

function applyMotionPreference() {
  clearTimeout(replayTimer);
  if (motionPreference.matches) {
    video.pause();
    stopFade();
    showStillFrame();
  } else {
    playVideo();
  }
}

video.addEventListener('loadeddata', () => {
  if (motionPreference.matches) showStillFrame();
});

video.addEventListener('playing', () => {
  if (!fadeFrame) fadeFrame = requestAnimationFrame(updateOpacity);
});

video.addEventListener('pause', stopFade);
video.addEventListener('waiting', stopFade);

video.addEventListener('ended', () => {
  stopFade();
  if (motionPreference.matches) return;

  video.style.opacity = '0';
  replayTimer = setTimeout(() => {
    video.currentTime = 0;
    playVideo();
  }, replayDelay);
});

motionPreference.addEventListener('change', applyMotionPreference);
applyMotionPreference();
