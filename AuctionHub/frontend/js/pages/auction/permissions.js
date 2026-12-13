export function isSeller(user, auction) {
  if (!user || !auction) {
    return false;
  }
  return user.id === auction.seller.id;
}

export function isAdmin(user) {
  return String(user?.role || '').toUpperCase() === 'ADMIN' || Boolean(user?.isAdmin);
}

export function canWatch(user, auction) {
  if (!user || !auction || isSeller(user, auction)) {
    return false;
  }
  return auction.state === 'SCHEDULED' || auction.state === 'ACTIVE';
}

export function canCancel(user, auction) {
  if (!user || !auction) {
    return false;
  }
  if (isSeller(user, auction)) {
    return auction.state === 'SCHEDULED';
  }
  if (isAdmin(user)) {
    return auction.state === 'SCHEDULED' || auction.state === 'ACTIVE';
  }
  return false;
}

export function canParticipate(user, auction) {
  return Boolean(user && !isSeller(user, auction) && auction?.state === 'ACTIVE');
}
