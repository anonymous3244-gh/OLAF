(() => {
	const dialog = document.getElementById('checklistDialog');
	if (!dialog) return;
	const form = document.getElementById('cleaningChecklistForm');
	const steps = [...dialog.querySelectorAll('[data-checklist-step]')];
	const video = document.getElementById('cameraVideo');
	const stage = document.getElementById('cameraStage');
	const reference = document.getElementById('referenceOverlay');
	const preview = document.getElementById('capturedPreview');
	const placeholder = document.getElementById('cameraPlaceholder');
	const previousSubmission = document.getElementById('previousSubmission');
	const previousSubmissionImage = document.getElementById('previousSubmissionImage');
	const correctionNote = document.getElementById('correctionNote');
	const capture = document.getElementById('capturePhoto');
	const retake = document.getElementById('retakePhoto');
	const comment = document.getElementById('stepComment');
	const message = document.getElementById('checklistMessage');
	const submit = document.getElementById('submitCleaning');
	const save = document.getElementById('saveCleaningProgress');
	const opacity = document.getElementById('overlayOpacity');
	const opacityValue = document.getElementById('overlayOpacityValue');
	let current = 0, stream = null;
	const currentStep = () => steps[current];
	const photoInput = step => step.querySelector('[data-photo-input]');
	const commentInput = step => step.querySelector('[data-comment-input]');
	const syncComment = () => { if (currentStep()) commentInput(currentStep()).value = comment.value; };
	const updateCompletion = () => {
		const complete = steps.filter(step => !!photoInput(step).value).length;
		document.getElementById('checklistCounter').textContent = complete + ' of ' + steps.length + ' photos captured';
		document.getElementById('stepPosition').textContent = (current + 1) + ' / ' + steps.length;
		submit.disabled = complete !== steps.length;
		save.disabled = false;
	};
	const render = () => {
		const step = currentStep();
		if (!step) return;
		document.getElementById('checklistNumber').textContent = String(current + 1).padStart(2, '0');
		document.getElementById('checklistStepTitle').textContent = step.dataset.title;
		document.getElementById('checklistInstructions').textContent = step.dataset.instructions;
		comment.value = commentInput(step).value || '';
		document.getElementById('previousStep').disabled = current === 0;
		document.getElementById('nextStep').disabled = current === steps.length - 1;
		reference.src = step.dataset.reference;
		reference.style.opacity = Number(opacity.value) / 100;
		const priorPhoto = step.dataset.previousPhoto;
		previousSubmission.hidden = step.dataset.correction !== 'true' || !priorPhoto;
		if (priorPhoto) previousSubmissionImage.src = priorPhoto;
		correctionNote.hidden = !step.dataset.reviewComment;
		correctionNote.textContent = step.dataset.reviewComment ? 'Manager feedback: ' + step.dataset.reviewComment : '';
		const captured = photoInput(step).value;
		if (captured) {
			preview.src = captured; preview.hidden = false; video.hidden = true; reference.hidden = true;
			capture.hidden = true; retake.hidden = false; placeholder.hidden = true;
			document.getElementById('photoState').textContent = 'Photo captured';
		} else {
			preview.hidden = true; video.hidden = false; reference.hidden = false;
			capture.hidden = false; retake.hidden = true;
			document.getElementById('photoState').textContent = 'No new photo captured';
			placeholder.hidden = !!stream;
		}
		updateCompletion();
	};
	const stopCamera = () => { if (stream) stream.getTracks().forEach(track => track.stop()); stream = null; video.srcObject = null; };
	const startCamera = async () => {
		if (stream) return;
		if (!navigator.mediaDevices?.getUserMedia) { placeholder.querySelector('small').textContent = 'Camera access is unavailable. Open this page over HTTPS on a supported device.'; return; }
		try {
			stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: 'environment' } }, audio: false });
			video.srcObject = stream; await video.play(); placeholder.hidden = true;
		} catch { placeholder.querySelector('small').textContent = 'Camera permission was not granted. Allow camera access in your browser settings and try again.'; placeholder.hidden = false; }
	};
	const open = async () => { current = 0; render(); dialog.showModal(); await startCamera(); if (!photoInput(currentStep()).value) placeholder.hidden = !!stream; };
	const post = async (url, closeOnSuccess) => {
		syncComment(); const button = closeOnSuccess ? submit : save; button.disabled = true; message.textContent = 'Saving…';
		try {
			const response = await fetch(url, { method: 'POST', body: new FormData(form) });
			if (response.status === 204) {
				if (closeOnSuccess) { stopCamera(); location.reload(); return; }
				message.textContent = 'Progress saved. You can close this checklist and resume later.';
			} else message.textContent = await response.text() || 'Unable to save your progress. Please try again.';
		} catch { message.textContent = 'Connection problem. Your progress has not been saved.'; }
		updateCompletion();
	};
	document.getElementById('openChecklist')?.addEventListener('click', open);
	document.getElementById('closeChecklist')?.addEventListener('click', () => dialog.close());
	dialog.addEventListener('close', stopCamera);
	dialog.addEventListener('cancel', event => { event.preventDefault(); dialog.close(); });
	comment.addEventListener('input', syncComment);
	document.getElementById('previousStep').addEventListener('click', () => { syncComment(); current = Math.max(0, current - 1); render(); });
	document.getElementById('nextStep').addEventListener('click', () => { syncComment(); current = Math.min(steps.length - 1, current + 1); render(); });
	opacity.addEventListener('input', () => { const value = Number(opacity.value); reference.style.opacity = value / 100; opacityValue.textContent = value + '%'; });
	capture.addEventListener('click', () => {
		if (!stream || !video.videoWidth) { message.textContent = 'Wait for the camera preview to become available before taking a photo.'; return; }
		const ratio = stage.clientWidth / stage.clientHeight;
		let sx = 0, sy = 0, sw = video.videoWidth, sh = video.videoHeight;
		if (sw / sh > ratio) { sw = sh * ratio; sx = (video.videoWidth - sw) / 2; }
		else { sh = sw / ratio; sy = (video.videoHeight - sh) / 2; }
		const scale = Math.min(1, 1280 / Math.max(sw, sh));
		const canvas = document.createElement('canvas'); canvas.width = Math.round(sw * scale); canvas.height = Math.round(sh * scale);
		canvas.getContext('2d').drawImage(video, sx, sy, sw, sh, 0, 0, canvas.width, canvas.height);
		photoInput(currentStep()).value = canvas.toDataURL('image/jpeg', 0.76);
		message.textContent = 'Photo captured. You can retake it before saving.'; render();
	});
	retake.addEventListener('click', () => { photoInput(currentStep()).value = ''; message.textContent = 'Retake this checklist photo.'; render(); startCamera(); });
	save.addEventListener('click', () => post('/Cleaning/SaveProgress', false));
	submit.addEventListener('click', () => { if (!submit.disabled) post('/Cleaning/Submit', true); });
	render();
})();