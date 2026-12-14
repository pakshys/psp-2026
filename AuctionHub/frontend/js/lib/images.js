export const PLACEHOLDER_IMAGE = '/svgs/placeholder.svg';

export function getImageItems(images) {
  if (!Array.isArray(images)) {
    return [];
  }

  const result = [];
  for (const item of images) {
    if (typeof item === 'string' && item.trim()) {
      result.push({ id: '', url: item.trim() });
    } else if (item && typeof item.url === 'string' && item.url.trim()) {
      result.push({ id: item.id || '', url: item.url.trim() });
    }
  }
  return result;
}
