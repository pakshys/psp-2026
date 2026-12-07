import {useNavigate} from 'react-router'
import {type Auction as AuctionItem, formatEurCents} from '@/api/auctions'
import {AuctionBadges} from './AuctionBadges'
import {CountdownBadge} from './CountdownBadge'

interface Properties {
	auction: AuctionItem
}

export function Auction({auction}: Properties) {
	const navigate = useNavigate()

	function handleOpen() {
		window.scrollTo(0, 0)
		navigate(`/${auction.id}`)
	}

	const priceLabel =
		auction.type === 'SEALED'
			? 'Sealed offer'
			: auction.state === 'ENDED' && auction.result?.outcome === 'SOLD'
				? `Sold · ${formatEurCents(auction.result.winningAmountCents)}`
				: formatEurCents(auction.currentPriceCents)

	return (
		<div
			role='button'
			tabIndex={0}
			onClick={handleOpen}
			onKeyDown={e => {
				if (e.key === 'Enter' || e.key === ' ') {
					e.preventDefault()
					handleOpen()
				}
			}}
			className='group cursor-pointer select-none overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm transition hover:shadow-md focus:outline-none focus:ring-2 focus:ring-indigo-500 dark:border-gray-800 dark:bg-gray-900'
		>
			<div className='relative aspect-4/3 w-full overflow-hidden bg-gray-100 dark:bg-gray-800'>
				{auction.images[0] ? (
					<img
						src={auction.images[0].url}
						alt={auction.title ?? 'Auction item'}
						loading='lazy'
						className='h-full w-full object-cover transition duration-300 group-hover:scale-105'
					/>
				) : (
					<div className='flex h-full items-center justify-center text-sm text-gray-400'>
						No image
					</div>
				)}

				<div className='absolute left-3 top-3'>
					<AuctionBadges type={auction.type} state={auction.state} />
				</div>

				{auction.isWatching && (
					<span className='absolute right-3 top-3 rounded bg-indigo-600 px-2 py-0.5 text-[11px] font-medium text-white'>
						Watching
					</span>
				)}
			</div>

			<div className='p-4'>
				<div className='mb-1 flex items-center justify-between text-xs text-gray-500 dark:text-gray-400'>
					<span>{auction.category ?? 'OTHER'}</span>
					<span>by {auction.seller.displayName}</span>
				</div>

				<h3 className='line-clamp-1 text-base font-semibold text-gray-900 dark:text-white'>
					{auction.title ?? 'Untitled Draft'}
				</h3>

				<div className='mt-3 flex items-baseline justify-between border-t border-gray-100 pt-3 dark:border-gray-800'>
					<span className='text-sm font-bold text-gray-900 dark:text-white'>{priceLabel}</span>

					{auction.state === 'ACTIVE' && (
						<CountdownBadge targetAt={auction.endAt} serverTime={auction.serverTime} />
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
		</div>
	)
}
