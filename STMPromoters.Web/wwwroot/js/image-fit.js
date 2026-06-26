(function () {
  'use strict';

  const TARGET_WIDTH = 1280;
  const TARGET_HEIGHT = 720;
  const JPEG_QUALITY = 0.92;

  window.fitPropertyImageFile = function fitPropertyImageFile(file) {
    return new Promise((resolve) => {
      if (!file || !file.type.startsWith('image/') || file.type === 'image/gif') {
        resolve(file);
        return;
      }

      const image = new Image();
      const objectUrl = URL.createObjectURL(file);

      image.onload = () => {
        URL.revokeObjectURL(objectUrl);
        const canvas = document.createElement('canvas');
        canvas.width = TARGET_WIDTH;
        canvas.height = TARGET_HEIGHT;
        const context = canvas.getContext('2d', { alpha: false });

        // Fill the fixed frame without cropping the actual foreground photo.
        const backgroundScale = Math.max(TARGET_WIDTH / image.width, TARGET_HEIGHT / image.height);
        const backgroundWidth = image.width * backgroundScale;
        const backgroundHeight = image.height * backgroundScale;
        context.filter = 'blur(28px) brightness(0.72)';
        context.drawImage(
          image,
          (TARGET_WIDTH - backgroundWidth) / 2,
          (TARGET_HEIGHT - backgroundHeight) / 2,
          backgroundWidth,
          backgroundHeight
        );

        context.filter = 'none';
        context.fillStyle = 'rgba(255,255,255,0.08)';
        context.fillRect(0, 0, TARGET_WIDTH, TARGET_HEIGHT);

        // Contain the complete original image and avoid quality-damaging upscaling.
        const foregroundScale = Math.min(
          TARGET_WIDTH / image.width,
          TARGET_HEIGHT / image.height,
          1
        );
        const foregroundWidth = Math.round(image.width * foregroundScale);
        const foregroundHeight = Math.round(image.height * foregroundScale);
        context.imageSmoothingEnabled = true;
        context.imageSmoothingQuality = 'high';
        context.drawImage(
          image,
          Math.round((TARGET_WIDTH - foregroundWidth) / 2),
          Math.round((TARGET_HEIGHT - foregroundHeight) / 2),
          foregroundWidth,
          foregroundHeight
        );

        canvas.toBlob((blob) => {
          if (!blob) {
            resolve(file);
            return;
          }

          resolve(new File([blob], file.name.replace(/\.[^.]+$/, '.jpg'), {
            type: 'image/jpeg',
            lastModified: Date.now()
          }));
        }, 'image/jpeg', JPEG_QUALITY);
      };

      image.onerror = () => {
        URL.revokeObjectURL(objectUrl);
        resolve(file);
      };

      image.src = objectUrl;
    });
  };
})();
