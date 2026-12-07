import {HttpResponse, http} from 'msw'
import type {Auction} from '@/api/auctions'

const now = Date.now()
const mins = (m: number) => new Date(now + m * 60_000).toISOString()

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
		startAt: mins(-45),
		endAt: mins(95),
		createdAt: mins(-120),
		pricing: {
			startingPriceCents: 140000,
			incrementCents: 5000
		},
		currentPriceCents: 155000,
		minimumBidCents: 160000,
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
		startAt: mins(-10),
		endAt: mins(40),
		createdAt: mins(-90),
		pricing: {
			startingPriceCents: 95000,
			floorPriceCents: 55000,
			decrementCents: 1500,
			stepSeconds: 30
		},
		currentPriceCents: 89000,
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
		startAt: mins(-60),
		endAt: mins(180),
		createdAt: mins(-240),
		pricing: {
			minimumOfferCents: 1200000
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
		startAt: mins(30),
		endAt: mins(360),
		createdAt: mins(-30),
		pricing: {
			startingPriceCents: 45000,
			incrementCents: 2500
		},
		currentPriceCents: 45000,
		minimumBidCents: 45000,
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
		description: 'Collector unit with keyboard and mouse, settled with a SOLD result.',
		category: 'ELECTRONICS',
		type: 'ASCENDING',
		state: 'ENDED',
		revision: 9,
		startAt: mins(-300),
		endAt: mins(-15),
		createdAt: mins(-400),
		pricing: {
			startingPriceCents: 180000,
			incrementCents: 10000
		},
		currentPriceCents: 240000,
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
			winningAmountCents: 240000,
			settledAt: mins(-15)
		},
		serverTime: new Date().toISOString()
	}
]

export const handlers = [
	http.get('/auctions', ({request}) => {
		const url = new URL(request.url)
		const q = url.searchParams.get('q')?.toLowerCase() ?? ''
		const category = url.searchParams.get('category') ?? ''
		const type = url.searchParams.get('type') ?? ''
		const state = url.searchParams.get('state') ?? ''
		const limit = Math.max(1, Math.min(100, Number(url.searchParams.get('limit') ?? '3')))
		const offset = Math.max(0, Number(url.searchParams.get('cursor') ?? '0'))

		const filtered = MOCK_AUCTIONS.filter(item => {
			if (state) {
				if (item.state !== state) return false
			} else if (item.state === 'DRAFT') {
				return false
			}
			if (category && item.category !== category) return false
			if (type && item.type !== type) return false
			if (q) {
				const matchTitle = item.title?.toLowerCase().includes(q)
				const matchDesc = item.description?.toLowerCase().includes(q)
				if (!matchTitle && !matchDesc) return false
			}
			return true
		})

		const nowIso = new Date().toISOString()
		const items = filtered
			.slice(offset, offset + limit)
			.map(a => ({...a, serverTime: nowIso}))
		const nextOffset = offset + limit
		const nextCursor = nextOffset < filtered.length ? String(nextOffset) : null

		return HttpResponse.json({
			items,
			nextCursor,
			serverTime: nowIso
		})
	}),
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
