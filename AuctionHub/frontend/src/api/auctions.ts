import * as v from 'valibot'

export const AuctionCategory = v.picklist([
	'COLLECTIBLES',
	'VEHICLES',
	'ELECTRONICS',
	'HOME',
	'EQUIPMENT',
	'OTHER'
])
export type AuctionCategory = v.InferOutput<typeof AuctionCategory>

export const AuctionType = v.picklist(['ASCENDING', 'DESCENDING', 'SEALED'])
export type AuctionType = v.InferOutput<typeof AuctionType>

export const AuctionState = v.picklist([
	'DRAFT',
	'SCHEDULED',
	'ACTIVE',
	'ENDED',
	'CANCELLED'
])
export type AuctionState = v.InferOutput<typeof AuctionState>

const SellerSummary = v.object({
	id: v.string(),
	displayName: v.string()
})

const AuctionImage = v.object({
	id: v.string(),
	url: v.string(),
	position: v.number()
})

const AuctionPricing = v.union([
	v.object({
		startingPriceCents: v.number(),
		incrementCents: v.number()
	}),
	v.object({
		startingPriceCents: v.number(),
		floorPriceCents: v.number(),
		decrementCents: v.number(),
		stepSeconds: v.number()
	}),
	v.object({
		minimumOfferCents: v.number()
	})
])

const AuctionResult = v.object({
	outcome: v.picklist(['SOLD', 'UNSOLD']),
	winningAmountCents: v.nullable(v.number()),
	settledAt: v.string()
})

export const Auction = v.object({
	id: v.string(),
	seller: SellerSummary,
	title: v.nullable(v.string()),
	description: v.optional(v.nullable(v.string())),
	category: v.nullable(AuctionCategory),
	type: AuctionType,
	state: AuctionState,
	revision: v.number(),
	startAt: v.nullable(v.string()),
	endAt: v.nullable(v.string()),
	createdAt: v.string(),
	pricing: v.optional(v.nullable(AuctionPricing)),
	currentPriceCents: v.nullable(v.number()),
	minimumBidCents: v.nullable(v.number()),
	nextPriceChangeAt: v.nullable(v.string()),
	images: v.array(AuctionImage),
	isWatching: v.boolean(),
	cancellationReason: v.optional(v.nullable(v.string())),
	result: v.optional(v.nullable(AuctionResult)),
	serverTime: v.string()
})
export type Auction = v.InferOutput<typeof Auction>

const AuctionPage = v.object({
	items: v.array(Auction),
	nextCursor: v.nullable(v.string()),
	serverTime: v.string()
})
export type AuctionPage = v.InferOutput<typeof AuctionPage>

export interface AuctionQueryParams {
	q?: string
	category?: AuctionCategory | ''
	type?: AuctionType | ''
	state?: AuctionState | ''
	limit?: number
	cursor?: string | null
}

export function formatEurCents(cents: number | null | undefined): string {
	if (cents === null || cents === undefined) return '—'
	return new Intl.NumberFormat('en-IE', {
		style: 'currency',
		currency: 'EUR'
	}).format(cents / 100)
}

export async function getAuctions(
	params: AuctionQueryParams = {}
): Promise<AuctionPage> {
	const search = new URLSearchParams()
	if (params.q?.trim()) search.set('q', params.q.trim())
	if (params.category) search.set('category', params.category)
	if (params.type) search.set('type', params.type)
	if (params.state) search.set('state', params.state)
	if (params.limit) search.set('limit', String(params.limit))
	if (params.cursor) search.set('cursor', params.cursor)

	const query = search.toString()
	const response = await fetch(query ? `/auctions?${query}` : '/auctions')
	if (!response.ok) {
		throw new Error('Failed to fetch auctions')
	}
	return v.parse(AuctionPage, await response.json())
}

export async function getAuctionById(auctionId: string): Promise<Auction> {
	const response = await fetch(`/auctions/${auctionId}`)
	if (!response.ok) {
		throw new Error('Failed to fetch auction')
	}
	return v.parse(Auction, await response.json())
}
