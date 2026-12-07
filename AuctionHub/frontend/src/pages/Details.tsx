import {useQuery} from '@tanstack/react-query'
import type {ChangeEvent, FormEvent} from 'react'
import {useCallback, useEffect, useState} from 'react'
import {Link, useParams} from 'react-router'
import {type Auction, formatEurCents, getAuctionById} from '@/api/auctions'
import {AuctionBadges} from '@/components/AuctionBadges'
import {CountdownBadge} from '@/components/CountdownBadge'
import {Head} from '@/components/Head'
import {LoadingOrError} from '@/components/LoadingOrError'

interface PanelProperties {
	auction: Auction
	bidEur: string
	confirmBuy: boolean
	onBidChange: (e: ChangeEvent<HTMLInputElement>) => void
	onBidSubmit: (e: FormEvent<HTMLFormElement>) => void
	onBuyClick: () => void
	onBuyConfirm: () => void
	onBuyCancel: () => void
}

function AscendingPanel({
	auction,
	bidEur,
	onBidChange,
	onBidSubmit
}: Pick<
	PanelProperties,
	'auction' | 'bidEur' | 'onBidChange' | 'onBidSubmit'
>) {
	return (
		<div>
			<div className='flex justify-between text-gray-500 text-xs'>
				<span>Current Price</span>
				<span>Minimum Next Bid</span>
			</div>
			<div className='mt-1 flex items-baseline justify-between'>
				<span className='font-bold text-2xl text-gray-900 dark:text-white'>
					{formatEurCents(auction.currentPriceCents)}
				</span>
				<span className='font-semibold text-indigo-600 text-sm dark:text-indigo-400'>
					{formatEurCents(auction.minimumBidCents)}
				</span>
			</div>
			{auction.state === 'ACTIVE' ? (
				<form className='mt-4 flex gap-2' onSubmit={onBidSubmit}>
					<input
						className='w-full rounded border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-800'
						min={(auction.minimumBidCents ?? 100) / 100}
						onChange={onBidChange}
						required={true}
						step='0.01'
						type='number'
						value={bidEur}
					/>
					<button
						className='shrink-0 rounded bg-indigo-600 px-4 py-2 font-medium text-sm text-white hover:bg-indigo-700'
						type='submit'
					>
						Place bid
					</button>
				</form>
			) : null}
		</div>
	)
}

function DescendingPanel({
	auction,
	confirmBuy,
	onBuyClick,
	onBuyConfirm,
	onBuyCancel
}: Pick<
	PanelProperties,
	'auction' | 'confirmBuy' | 'onBuyClick' | 'onBuyConfirm' | 'onBuyCancel'
>) {
	const hasFloor = Boolean(
		auction.pricing && 'floorPriceCents' in auction.pricing
	)
	const canBuy =
		auction.state === 'ACTIVE' && auction.currentPriceCents !== null

	return (
		<div>
			<p className='text-gray-500 text-xs'>Current Descending Price</p>
			<p className='mt-1 font-bold text-3xl text-gray-900 dark:text-white'>
				{formatEurCents(auction.currentPriceCents)}
			</p>
			{hasFloor && auction.pricing && 'floorPriceCents' in auction.pricing ? (
				<p className='mt-1 text-gray-500 text-xs'>
					Floor: {formatEurCents(auction.pricing.floorPriceCents)} · Decrements{' '}
					{formatEurCents(auction.pricing.decrementCents)} every{' '}
					{auction.pricing.stepSeconds}s
				</p>
			) : null}
			{canBuy ? (
				<div className='mt-4'>
					{confirmBuy ? (
						<div className='flex gap-2'>
							<button
								className='w-full rounded bg-emerald-600 px-4 py-2 font-semibold text-sm text-white hover:bg-emerald-700'
								onClick={onBuyConfirm}
								type='button'
							>
								Confirm Buy ({formatEurCents(auction.currentPriceCents)})
							</button>
							<button
								className='rounded border border-gray-300 px-3 py-2 text-xs dark:border-gray-700'
								onClick={onBuyCancel}
								type='button'
							>
								Cancel
							</button>
						</div>
					) : (
						<button
							className='w-full rounded bg-indigo-600 px-4 py-2 font-medium text-sm text-white hover:bg-indigo-700'
							onClick={onBuyClick}
							type='button'
						>
							Buy at {formatEurCents(auction.currentPriceCents)}
						</button>
					)}
				</div>
			) : null}
		</div>
	)
}

function SealedPanel({
	auction,
	bidEur,
	onBidChange,
	onBidSubmit
}: Pick<
	PanelProperties,
	'auction' | 'bidEur' | 'onBidChange' | 'onBidSubmit'
>) {
	const hasMin = Boolean(
		auction.pricing && 'minimumOfferCents' in auction.pricing
	)

	return (
		<div>
			<p className='text-gray-500 text-xs'>Sealed-Bid Mechanism</p>
			<p className='mt-1 text-gray-700 text-sm dark:text-gray-300'>
				Submit one immutable hidden offer. Highest offer wins at the deadline.
			</p>
			{hasMin && auction.pricing && 'minimumOfferCents' in auction.pricing ? (
				<p className='mt-1 font-medium text-gray-500 text-xs'>
					Minimum offer: {formatEurCents(auction.pricing.minimumOfferCents)}
				</p>
			) : null}
			{auction.state === 'ACTIVE' ? (
				<form className='mt-4 flex gap-2' onSubmit={onBidSubmit}>
					<input
						className='w-full rounded border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-800'
						onChange={onBidChange}
						required={true}
						step='0.01'
						type='number'
						value={bidEur}
					/>
					<button
						className='shrink-0 rounded bg-indigo-600 px-4 py-2 font-medium text-sm text-white hover:bg-indigo-700'
						type='submit'
					>
						Submit sealed offer
					</button>
				</form>
			) : null}
		</div>
	)
}

function MechanismPanel(props: PanelProperties) {
	const {auction} = props
	if (auction.state === 'ENDED' && auction.result) {
		return (
			<div>
				<p className='font-semibold text-gray-500 text-xs uppercase'>
					Final Result
				</p>
				<p className='mt-1 font-bold text-2xl text-gray-900 dark:text-white'>
					{auction.result.outcome}
					{auction.result.winningAmountCents === null
						? ''
						: ` · ${formatEurCents(auction.result.winningAmountCents)}`}
				</p>
			</div>
		)
	}
	if (auction.type === 'ASCENDING') return <AscendingPanel {...props} />
	if (auction.type === 'DESCENDING') return <DescendingPanel {...props} />
	return <SealedPanel {...props} />
}

function defaultOfferEur(auction: Auction): string {
	if (auction.type === 'ASCENDING' && auction.minimumBidCents !== null) {
		return (auction.minimumBidCents / 100).toFixed(2)
	}
	if (
		auction.type === 'SEALED' &&
		auction.pricing &&
		'minimumOfferCents' in auction.pricing
	) {
		return (auction.pricing.minimumOfferCents / 100).toFixed(2)
	}
	return ''
}

function useAuctionDetails(auction: Auction | undefined) {
	const [bidEur, setBidEur] = useState('')
	const [isWatching, setIsWatching] = useState<boolean | null>(null)
	const [confirmBuy, setConfirmBuy] = useState(false)
	const [submittedNotice, setSubmittedNotice] = useState<string | null>(null)

	useEffect(() => {
		if (!auction) return
		if (isWatching === null) setIsWatching(auction.isWatching)
		if (!bidEur) {
			const initial = defaultOfferEur(auction)
			if (initial) setBidEur(initial)
		}
	}, [auction, bidEur, isWatching])

	const onToggleWatch = useCallback(() => {
		setIsWatching(prev => !(prev ?? auction?.isWatching ?? false))
	}, [auction?.isWatching])

	const onBidChange = useCallback(
		(e: ChangeEvent<HTMLInputElement>) => setBidEur(e.target.value),
		[]
	)
	const onBuyClick = useCallback(() => setConfirmBuy(true), [])
	const onBuyCancel = useCallback(() => setConfirmBuy(false), [])

	const onBidSubmit = useCallback(
		(e: FormEvent<HTMLFormElement>) => {
			e.preventDefault()
			const cents = Math.round(Number(bidEur) * 100)
			setSubmittedNotice(
				`Offer of ${formatEurCents(cents)} prepared (Idempotency-Key: ${crypto.randomUUID().slice(0, 8)}…)`
			)
		},
		[bidEur]
	)

	const onBuyConfirm = useCallback(() => {
		setConfirmBuy(false)
		setSubmittedNotice(
			`Purchase confirmed at expectedPriceCents = ${auction?.currentPriceCents} (${formatEurCents(auction?.currentPriceCents)})`
		)
	}, [auction?.currentPriceCents])

	return {
		bidEur,
		confirmBuy,
		isWatching,
		onBidChange,
		onBidSubmit,
		onBuyCancel,
		onBuyClick,
		onBuyConfirm,
		onToggleWatch,
		submittedNotice
	}
}

interface SidebarProperties extends PanelProperties {
	watching: boolean
	canWatch: boolean
	submittedNotice: string | null
	onToggleWatch: () => void
}

function AuctionSidebar({
	auction,
	watching,
	canWatch,
	submittedNotice,
	onToggleWatch,
	...panelProps
}: SidebarProperties) {
	return (
		<div className='flex flex-col gap-5'>
			<div>
				<div className='mb-2 flex flex-wrap items-center gap-2'>
					<AuctionBadges state={auction.state} type={auction.type} />
					<span className='text-gray-500 text-xs'>
						{auction.category ?? 'OTHER'} · Seller: {auction.seller.displayName}
					</span>
				</div>
				<h1 className='font-bold text-2xl text-gray-900 dark:text-white'>
					{auction.title ?? 'Untitled'}
				</h1>
				<div className='mt-2'>
					{auction.state === 'ACTIVE' ? (
						<CountdownBadge
							serverTime={auction.serverTime}
							targetAt={auction.endAt}
						/>
					) : null}
					{auction.state === 'SCHEDULED' ? (
						<CountdownBadge
							prefix='Starts in'
							serverTime={auction.serverTime}
							targetAt={auction.startAt}
						/>
					) : null}
				</div>
			</div>
			{canWatch ? (
				<div>
					<button
						className='rounded border border-gray-300 px-3 py-1.5 font-medium text-gray-700 text-xs transition hover:bg-gray-50 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800'
						onClick={onToggleWatch}
						type='button'
					>
						{watching ? '★ Watching (Unwatch)' : '☆ Watch auction'}
					</button>
				</div>
			) : null}
			<div className='rounded-lg border border-gray-200 bg-gray-50 p-5 dark:border-gray-800 dark:bg-gray-900'>
				<MechanismPanel {...panelProps} auction={auction} />
				{submittedNotice ? (
					<p className='mt-3 rounded bg-indigo-50 p-2.5 font-medium text-indigo-800 text-xs dark:bg-indigo-950/60 dark:text-indigo-200'>
						{submittedNotice}
					</p>
				) : null}
			</div>
			<div className='rounded-lg border border-gray-200 p-4 text-gray-600 text-xs dark:border-gray-800 dark:text-gray-400'>
				<div className='flex justify-between py-1'>
					<span>Start (local)</span>
					<span>
						{auction.startAt ? new Date(auction.startAt).toLocaleString() : '—'}
					</span>
				</div>
				<div className='flex justify-between py-1'>
					<span>Deadline (local)</span>
					<span>
						{auction.endAt ? new Date(auction.endAt).toLocaleString() : '—'}
					</span>
				</div>
			</div>
		</div>
	)
}

export function Details() {
	const params = useParams()
	const auctionId = params['auctionId'] ?? ''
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
	const state = useAuctionDetails(auction)

	if (isPending || isError)
		return <LoadingOrError error={error as Error | undefined} />

	const watching = state.isWatching ?? auction.isWatching
	const canWatch = Boolean(
		auction.state === 'SCHEDULED' || auction.state === 'ACTIVE' || watching
	)

	return (
		<>
			<Head title={`${auction.title ?? 'Auction'} — AuctionHub`} />
			<div className='mx-auto max-w-4xl px-4 py-8 sm:px-6'>
				<div className='mb-6 flex items-center justify-between'>
					<Link
						className='inline-flex items-center font-medium text-gray-600 text-sm hover:text-gray-900 dark:text-gray-400 dark:hover:text-white'
						to='/'
					>
						&larr; Back to Browse
					</Link>
					<span className='font-mono text-gray-400 text-xs'>
						rev.{auction.revision}
					</span>
				</div>
				<div className='grid gap-8 md:grid-cols-2'>
					<div>
						<div className='aspect-4/3 overflow-hidden rounded-lg border border-gray-200 bg-gray-100 dark:border-gray-800 dark:bg-gray-900'>
							{auction.images[0] ? (
								<img
									alt={auction.title ?? 'Auction item'}
									className='h-full w-full object-cover'
									height={600}
									src={auction.images[0].url}
									width={800}
								/>
							) : (
								<div className='flex h-full items-center justify-center text-gray-400 text-sm'>
									No image
								</div>
							)}
						</div>
						<div className='mt-6'>
							<h2 className='mb-2 font-semibold text-gray-500 text-xs uppercase tracking-wider'>
								Description
							</h2>
							<p className='whitespace-pre-line text-gray-700 text-sm leading-relaxed dark:text-gray-300'>
								{auction.description ?? 'No description provided.'}
							</p>
						</div>
					</div>
					<AuctionSidebar
						auction={auction}
						bidEur={state.bidEur}
						canWatch={canWatch}
						confirmBuy={state.confirmBuy}
						onBidChange={state.onBidChange}
						onBidSubmit={state.onBidSubmit}
						onBuyCancel={state.onBuyCancel}
						onBuyClick={state.onBuyClick}
						onBuyConfirm={state.onBuyConfirm}
						onToggleWatch={state.onToggleWatch}
						submittedNotice={state.submittedNotice}
						watching={watching}
					/>
				</div>
			</div>
		</>
	)
}
