import {useQuery} from '@tanstack/react-query'
import {useEffect, useState} from 'react'
import {Link, useParams} from 'react-router'
import {formatEurCents, getAuctionById} from '@/api/auctions'
import {AuctionBadges} from '@/components/AuctionBadges'
import {CountdownBadge} from '@/components/CountdownBadge'
import {Head} from '@/components/Head'
import {LoadingOrError} from '@/components/LoadingOrError'

export function Details() {
	const params = useParams()
	const auctionId = params['auctionId'] ?? ''

	const [bidEur, setBidEur] = useState('')
	const [isWatching, setIsWatching] = useState<boolean | null>(null)
	const [confirmBuy, setConfirmBuy] = useState(false)
	const [submittedNotice, setSubmittedNotice] = useState<string | null>(null)

	const {
		isPending,
		isError,
		error,
		data: auction
	} = useQuery({
		queryKey: ['auction', auctionId],
		queryFn: () => getAuctionById(auctionId),
		enabled: Boolean(auctionId)
	})

	useEffect(() => {
		if (!auction) return
		if (isWatching === null) {
			setIsWatching(auction.isWatching)
		}
		if (!bidEur) {
			if (auction.type === 'ASCENDING' && auction.minimumBidCents !== null) {
				setBidEur((auction.minimumBidCents / 100).toFixed(2))
			} else if (
				auction.type === 'SEALED' &&
				auction.pricing &&
				'minimumOfferCents' in auction.pricing
			) {
				setBidEur((auction.pricing.minimumOfferCents / 100).toFixed(2))
			}
		}
	}, [auction, bidEur, isWatching])

	if (isPending || isError) {
		return <LoadingOrError error={error as Error | undefined} />
	}

	const watching = isWatching ?? auction.isWatching
	const canWatch =
		auction.state === 'SCHEDULED' || auction.state === 'ACTIVE' || watching

	return (
		<>
			<Head title={`${auction.title ?? 'Auction'} — AuctionHub`} />
			<div className='mx-auto max-w-4xl px-4 py-8 sm:px-6'>
				<div className='mb-6 flex items-center justify-between'>
					<Link
						to='/'
						className='inline-flex items-center text-sm font-medium text-gray-600 hover:text-gray-900 dark:text-gray-400 dark:hover:text-white'
					>
						&larr; Back to Browse
					</Link>
					<span className='font-mono text-xs text-gray-400'>rev.{auction.revision}</span>
				</div>

				<div className='grid gap-8 md:grid-cols-2'>
					<div>
						<div className='aspect-4/3 overflow-hidden rounded-lg border border-gray-200 bg-gray-100 dark:border-gray-800 dark:bg-gray-900'>
							{auction.images[0] ? (
								<img
									src={auction.images[0].url}
									alt={auction.title ?? 'Auction item'}
									className='h-full w-full object-cover'
								/>
							) : (
								<div className='flex h-full items-center justify-center text-sm text-gray-400'>
									No image
								</div>
							)}
						</div>

						<div className='mt-6'>
							<h2 className='mb-2 text-xs font-semibold uppercase tracking-wider text-gray-500'>
								Description
							</h2>
							<p className='whitespace-pre-line text-sm leading-relaxed text-gray-700 dark:text-gray-300'>
								{auction.description ?? 'No description provided.'}
							</p>
						</div>
					</div>

					<div className='flex flex-col gap-5'>
						<div>
							<div className='mb-2 flex flex-wrap items-center gap-2'>
								<AuctionBadges type={auction.type} state={auction.state} />
								<span className='text-xs text-gray-500'>
									{auction.category ?? 'OTHER'} · Seller: {auction.seller.displayName}
								</span>
							</div>

							<h1 className='text-2xl font-bold text-gray-900 dark:text-white'>
								{auction.title ?? 'Untitled'}
							</h1>

							<div className='mt-2'>
								{auction.state === 'ACTIVE' && (
									<CountdownBadge
										targetAt={auction.endAt}
										serverTime={auction.serverTime}
									/>
								)}
								{auction.state === 'SCHEDULED' && (
									<CountdownBadge
										targetAt={auction.startAt}
										serverTime={auction.serverTime}
										prefix='Starts in'
									/>
								)}
							</div>
						</div>

						{canWatch && (
							<div>
								<button
									type='button'
									onClick={() => setIsWatching(prev => !(prev ?? auction.isWatching))}
									className='rounded border border-gray-300 px-3 py-1.5 text-xs font-medium text-gray-700 transition hover:bg-gray-50 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800'
								>
									{watching ? '★ Watching (Unwatch)' : '☆ Watch auction'}
								</button>
							</div>
						)}

						<div className='rounded-lg border border-gray-200 bg-gray-50 p-5 dark:border-gray-800 dark:bg-gray-900'>
							{auction.state === 'ENDED' && auction.result ? (
								<div>
									<p className='text-xs font-semibold uppercase text-gray-500'>
										Final Result
									</p>
									<p className='mt-1 text-2xl font-bold text-gray-900 dark:text-white'>
										{auction.result.outcome}
										{auction.result.winningAmountCents !== null &&
											` · ${formatEurCents(auction.result.winningAmountCents)}`}
									</p>
								</div>
							) : auction.type === 'ASCENDING' ? (
								<div>
									<div className='flex justify-between text-xs text-gray-500'>
										<span>Current Price</span>
										<span>Minimum Next Bid</span>
									</div>
									<div className='mt-1 flex items-baseline justify-between'>
										<span className='text-2xl font-bold text-gray-900 dark:text-white'>
											{formatEurCents(auction.currentPriceCents)}
										</span>
										<span className='text-sm font-semibold text-indigo-600 dark:text-indigo-400'>
											{formatEurCents(auction.minimumBidCents)}
										</span>
									</div>

									{auction.state === 'ACTIVE' && (
										<form
											onSubmit={e => {
												e.preventDefault()
												const cents = Math.round(Number(bidEur) * 100)
												setSubmittedNotice(
													`Bid of ${formatEurCents(cents)} prepared (Idempotency-Key: ${crypto.randomUUID().slice(0, 8)}…)`
												)
											}}
											className='mt-4 flex gap-2'
										>
											<input
												type='number'
												step='0.01'
												min={(auction.minimumBidCents ?? 100) / 100}
												required
												value={bidEur}
												onChange={e => setBidEur(e.target.value)}
												className='w-full rounded border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-800'
											/>
											<button
												type='submit'
												className='shrink-0 rounded bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700'
											>
												Place bid
											</button>
										</form>
									)}
								</div>
							) : auction.type === 'DESCENDING' ? (
								<div>
									<p className='text-xs text-gray-500'>Current Descending Price</p>
									<p className='mt-1 text-3xl font-bold text-gray-900 dark:text-white'>
										{formatEurCents(auction.currentPriceCents)}
									</p>
									{auction.pricing && 'floorPriceCents' in auction.pricing && (
										<p className='mt-1 text-xs text-gray-500'>
											Floor: {formatEurCents(auction.pricing.floorPriceCents)} · Decrements{' '}
											{formatEurCents(auction.pricing.decrementCents)} every{' '}
											{auction.pricing.stepSeconds}s
										</p>
									)}

									{auction.state === 'ACTIVE' && auction.currentPriceCents !== null && (
										<div className='mt-4'>
											{confirmBuy ? (
												<div className='flex gap-2'>
													<button
														type='button'
														onClick={() => {
															setConfirmBuy(false)
															setSubmittedNotice(
																`Purchase confirmed at expectedPriceCents = ${auction.currentPriceCents} (${formatEurCents(auction.currentPriceCents)})`
															)
														}}
														className='w-full rounded bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700'
													>
														Confirm Buy ({formatEurCents(auction.currentPriceCents)})
													</button>
													<button
														type='button'
														onClick={() => setConfirmBuy(false)}
														className='rounded border border-gray-300 px-3 py-2 text-xs dark:border-gray-700'
													>
														Cancel
													</button>
												</div>
											) : (
												<button
													type='button'
													onClick={() => setConfirmBuy(true)}
													className='w-full rounded bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700'
												>
													Buy at {formatEurCents(auction.currentPriceCents)}
												</button>
											)}
										</div>
									)}
								</div>
							) : (
								<div>
									<p className='text-xs text-gray-500'>Sealed-Bid Mechanism</p>
									<p className='mt-1 text-sm text-gray-700 dark:text-gray-300'>
										Submit one immutable hidden offer. Highest offer wins at the deadline.
									</p>
									{auction.pricing && 'minimumOfferCents' in auction.pricing && (
										<p className='mt-1 text-xs font-medium text-gray-500'>
											Minimum offer: {formatEurCents(auction.pricing.minimumOfferCents)}
										</p>
									)}

									{auction.state === 'ACTIVE' && (
										<form
											onSubmit={e => {
												e.preventDefault()
												const cents = Math.round(Number(bidEur) * 100)
												setSubmittedNotice(
													`Immutable sealed offer of ${formatEurCents(cents)} prepared.`
												)
											}}
											className='mt-4 flex gap-2'
										>
											<input
												type='number'
												step='0.01'
												required
												value={bidEur}
												onChange={e => setBidEur(e.target.value)}
												className='w-full rounded border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-800'
											/>
											<button
												type='submit'
												className='shrink-0 rounded bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700'
											>
												Submit sealed offer
											</button>
										</form>
									)}
								</div>
							)}

							{submittedNotice && (
								<p className='mt-3 rounded bg-indigo-50 p-2.5 text-xs font-medium text-indigo-800 dark:bg-indigo-950/60 dark:text-indigo-200'>
									{submittedNotice}
								</p>
							)}
						</div>

						<div className='rounded-lg border border-gray-200 p-4 text-xs text-gray-600 dark:border-gray-800 dark:text-gray-400'>
							<div className='flex justify-between py-1'>
								<span>Start (local)</span>
								<span>
									{auction.startAt ? new Date(auction.startAt).toLocaleString() : '—'}
								</span>
							</div>
							<div className='flex justify-between py-1'>
								<span>Deadline (local)</span>
								<span>{auction.endAt ? new Date(auction.endAt).toLocaleString() : '—'}</span>
							</div>
						</div>
					</div>
				</div>
			</div>
		</>
	)
}
