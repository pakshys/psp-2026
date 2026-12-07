import {Link} from 'react-router'
import {type Auction as AuctionItem, formatEurCents} from '@/api/auctions'
import {AuctionBadges} from './AuctionBadges'
import {CountdownBadge} from './CountdownBadge'

interface Properties {
	auction: AuctionItem
}

function getPriceLabel(auction: AuctionItem): string {
	if (auction.type === 'SEALED') {
		return 'Sealed offer'
	}
	if (auction.state === 'ENDED' && auction.result?.outcome === 'SOLD') {
		return `Sold · ${formatEurCents(auction.result.winningAmountCents)}`
	}
	return formatEurCents(auction.currentPriceCents)
}

function handleClick() {
	globalThis.scrollTo(0, 0)
}

export function Auction({auction}: Properties) {
	const priceLabel = getPriceLabel(auction)

	return (
		<Link
			className='group block select-none overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm transition hover:shadow-md focus:outline-none focus:ring-2 focus:ring-indigo-500 dark:border-gray-800 dark:bg-gray-900'
			onClick={handleClick}
			to={`/${auction.id}`}
		>
			<div className='relative aspect-4/3 w-full overflow-hidden bg-gray-100 dark:bg-gray-800'>
				{auction.images[0] ? (
					<img
						alt={auction.title ?? 'Auction item'}
						className='h-full w-full object-cover transition duration-300 group-hover:scale-105'
						height={300}
						loading='lazy'
						src={auction.images[0].url}
						width={400}
					/>
				) : (
					<div className='flex h-full items-center justify-center text-gray-400 text-sm'>
						No image
					</div>
				)}

				<div className='absolute top-3 left-3'>
					<AuctionBadges state={auction.state} type={auction.type} />
				</div>

				{Boolean(auction.isWatching) && (
					<span className='absolute top-3 right-3 rounded bg-indigo-600 px-2 py-0.5 font-medium text-[11px] text-white'>
						Watching
					</span>
				)}
			</div>

			<div className='p-4'>
				<div className='mb-1 flex items-center justify-between text-gray-500 text-xs dark:text-gray-400'>
					<span>{auction.category ?? 'OTHER'}</span>
					<span>by {auction.seller.displayName}</span>
				</div>

				<h3 className='line-clamp-1 font-semibold text-base text-gray-900 dark:text-white'>
					{auction.title ?? 'Untitled Draft'}
				</h3>

				<div className='mt-3 flex items-baseline justify-between border-gray-100 border-t pt-3 dark:border-gray-800'>
					<span className='font-bold text-gray-900 text-sm dark:text-white'>
						{priceLabel}
					</span>

					{auction.state === 'ACTIVE' && (
						<CountdownBadge
							serverTime={auction.serverTime}
							targetAt={auction.endAt}
						/>
					)}
					{auction.state === 'SCHEDULED' && (
						<CountdownBadge
							prefix='Starts in'
							serverTime={auction.serverTime}
							targetAt={auction.startAt}
						/>
					)}
				</div>
			</div>
		</Link>
	)
}
