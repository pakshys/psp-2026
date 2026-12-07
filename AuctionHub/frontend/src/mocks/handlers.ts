import {HttpResponse, http} from 'msw'
import type {Auction} from '@/api/auctions'

function minutesFromNow(minutes: number): string {
	return new Date(Date.now() + minutes * 60_000).toISOString()
}

export const MOCK_AUCTIONS: Auction[] = [
	{
		id: 'a1000000-0000-4000-8000-000000000001',
		seller: {
			id: '22222222-2222-4222-8222-222222222222',
			displayName: 'AuctionHub Mock Data'
		},
		title: 'Leica M3 Double Stroke (1955) + 50mm Summicron',
		description:
			'Serviced 35mm rangefinder camera with clean shutter curtains, bright framelines, and original leather case.',
		category: 'COLLECTIBLES',
		type: 'ASCENDING',
		state: 'ACTIVE',
		revision: 4,
		startAt: minutesFromNow(-45),
		endAt: minutesFromNow(95),
		createdAt: minutesFromNow(-120),
		pricing: {
			startingPriceCents: 140_000,
			incrementCents: 5000
		},
		currentPriceCents: 155_000,
		minimumBidCents: 160_000,
		nextPriceChangeAt: null,
		images: [
			{
				id: 'img-1',
				url: 'https://images.unsplash.com/photo-1516035069371-29a1b244cc32?auto=format&fit=crop&w=900&q=80',
				position: 0
			}
		],
		isWatching: true,
		cancellationReason: null,
		result: null,
		serverTime: new Date().toISOString()
	},
	{
		id: 'a2000000-0000-4000-8000-000000000002',
		seller: {
			id: '22222222-2222-4222-8222-222222222222',
			displayName: 'AuctionHub Mock Data'
		},
		title: 'Herman Miller Aeron Remastered (Size B)',
		description:
			'Graphite frame with PostureFit SL. Price drops in fixed steps in EUR cents until purchased or floor is reached.',
		category: 'HOME',
		type: 'DESCENDING',
		state: 'ACTIVE',
		revision: 2,
		startAt: minutesFromNow(-10),
		endAt: minutesFromNow(40),
		createdAt: minutesFromNow(-90),
		pricing: {
			startingPriceCents: 95_000,
			floorPriceCents: 55_000,
			decrementCents: 1500,
			stepSeconds: 30
		},
		currentPriceCents: 89_000,
		minimumBidCents: null,
		nextPriceChangeAt: new Date(Date.now() + 30_000).toISOString(),
		images: [
			{
				id: 'img-2',
				url: 'https://images.unsplash.com/photo-1505843490538-5133c6c7d0e1?auto=format&fit=crop&w=900&q=80',
				position: 0
			}
		],
		isWatching: false,
		cancellationReason: null,
		result: null,
		serverTime: new Date().toISOString()
	},
	{
		id: 'a3000000-0000-4000-8000-000000000003',
		seller: {
			id: '22222222-2222-4222-8222-222222222222',
			displayName: 'AuctionHub Mock Data'
		},
		title: '1989 BMW E30 325i Sport Coupé',
		description:
			'Single immutable sealed offer per bidder. Highest offer at the deadline wins and pays its offered amount.',
		category: 'VEHICLES',
		type: 'SEALED',
		state: 'ACTIVE',
		revision: 1,
		startAt: minutesFromNow(-60),
		endAt: minutesFromNow(180),
		createdAt: minutesFromNow(-240),
		pricing: {
			minimumOfferCents: 1_200_000
		},
		currentPriceCents: null,
		minimumBidCents: null,
		nextPriceChangeAt: null,
		images: [
			{
				id: 'img-3',
				url: 'https://images.unsplash.com/photo-1555215695-3004980ad54e?auto=format&fit=crop&w=900&q=80',
				position: 0
			}
		],
		isWatching: false,
		cancellationReason: null,
		result: null,
		serverTime: new Date().toISOString()
	},
	{
		id: 'a4000000-0000-4000-8000-000000000004',
		seller: {
			id: '22222222-2222-4222-8222-222222222222',
			displayName: 'AuctionHub Mock Data'
		},
		title: 'Tektronix 2465B 400MHz Analog Oscilloscope',
		description:
			'Four-channel analog oscilloscope with probes and manual, scheduled to open shortly.',
		category: 'EQUIPMENT',
		type: 'ASCENDING',
		state: 'SCHEDULED',
		revision: 1,
		startAt: minutesFromNow(30),
		endAt: minutesFromNow(360),
		createdAt: minutesFromNow(-30),
		pricing: {
			startingPriceCents: 45_000,
			incrementCents: 2500
		},
		currentPriceCents: 45_000,
		minimumBidCents: 45_000,
		nextPriceChangeAt: null,
		images: [
			{
				id: 'img-4',
				url: 'https://images.unsplash.com/photo-1581092160562-40aa08e78837?auto=format&fit=crop&w=900&q=80',
				position: 0
			}
		],
		isWatching: false,
		cancellationReason: null,
		result: null,
		serverTime: new Date().toISOString()
	},
	{
		id: 'a5000000-0000-4000-8000-000000000005',
		seller: {
			id: '22222222-2222-4222-8222-222222222222',
			displayName: 'AuctionHub Mock Data'
		},
		title: 'Apple Macintosh 128K (1984) Original Boxed',
		description:
			'Collector unit with keyboard and mouse, settled with a SOLD result.',
		category: 'ELECTRONICS',
		type: 'ASCENDING',
		state: 'ENDED',
		revision: 9,
		startAt: minutesFromNow(-300),
		endAt: minutesFromNow(-15),
		createdAt: minutesFromNow(-400),
		pricing: {
			startingPriceCents: 180_000,
			incrementCents: 10_000
		},
		currentPriceCents: 240_000,
		minimumBidCents: null,
		nextPriceChangeAt: null,
		images: [
			{
				id: 'img-5',
				url: 'https://images.unsplash.com/photo-1517694712202-14dd9538aa97?auto=format&fit=crop&w=900&q=80',
				position: 0
			}
		],
		isWatching: true,
		cancellationReason: null,
		result: {
			outcome: 'SOLD',
			winningAmountCents: 240_000,
			settledAt: minutesFromNow(-15)
		},
		serverTime: new Date().toISOString()
	}
]

interface FilterCriteria {
	q: string
	category: string
	type: string
	state: string
}

function matchesAuctionFilters(
	item: Auction,
	criteria: FilterCriteria
): boolean {
	const stateMatches = criteria.state
		? item.state === criteria.state
		: item.state !== 'DRAFT'
	if (!stateMatches) return false
	if (criteria.category && item.category !== criteria.category) return false
	if (criteria.type && item.type !== criteria.type) return false
	if (!criteria.q) return true

	const inTitle = item.title?.toLowerCase().includes(criteria.q) ?? false
	const inDesc = item.description?.toLowerCase().includes(criteria.q) ?? false
	return inTitle || inDesc
}

function listAuctions(url: URL) {
	const criteria: FilterCriteria = {
		q: url.searchParams.get('q')?.toLowerCase() ?? '',
		category: url.searchParams.get('category') ?? '',
		type: url.searchParams.get('type') ?? '',
		state: url.searchParams.get('state') ?? ''
	}
	const limit = Math.max(
		1,
		Math.min(100, Number(url.searchParams.get('limit') ?? '3'))
	)
	const offset = Math.max(0, Number(url.searchParams.get('cursor') ?? '0'))

	const filtered = MOCK_AUCTIONS.filter(item =>
		matchesAuctionFilters(item, criteria)
	)
	const nowIso = new Date().toISOString()
	const items = filtered
		.slice(offset, offset + limit)
		.map(a => ({...a, serverTime: nowIso}))
	const nextOffset = offset + limit
	const nextCursor = nextOffset < filtered.length ? String(nextOffset) : null

	return HttpResponse.json({items, nextCursor, serverTime: nowIso})
}

export const handlers = [
	http.get('/auctions', ({request}) => listAuctions(new URL(request.url))),
	http.get('/auctions/:auctionId', ({params}) => {
		const auctionId = String(params['auctionId'] ?? '')
		const found = MOCK_AUCTIONS.find(a => a.id === auctionId)
		if (!found) {
			return HttpResponse.json(
				{
					error: {
						code: 'NOT_FOUND',
						message: 'Auction not found.',
						requestId: crypto.randomUUID()
					},
					serverTime: new Date().toISOString()
				},
				{status: 404}
			)
		}
		return HttpResponse.json({...found, serverTime: new Date().toISOString()})
	})
]
