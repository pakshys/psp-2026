import {useQuery} from '@tanstack/react-query'
import {useMemo, useState} from 'react'
import {
	type AuctionCategory,
	type AuctionState,
	type AuctionType,
	getAuctions
} from '@/api/auctions'
import {Auction} from '@/components/Auction'
import {Head} from '@/components/Head'
import {LoadingOrError} from '@/components/LoadingOrError'

const CATEGORIES: AuctionCategory[] = [
	'COLLECTIBLES',
	'VEHICLES',
	'ELECTRONICS',
	'HOME',
	'EQUIPMENT',
	'OTHER'
]
const TYPES: AuctionType[] = ['ASCENDING', 'DESCENDING', 'SEALED']
const STATES: AuctionState[] = ['ACTIVE', 'SCHEDULED', 'ENDED', 'CANCELLED']

export function Gallery() {
	const [q, setQ] = useState('')
	const [category, setCategory] = useState<AuctionCategory | ''>('')
	const [type, setType] = useState<AuctionType | ''>('')
	const [state, setState] = useState<AuctionState | ''>('')

	const {isPending, isError, error, data} = useQuery({
		queryKey: ['auctions'],
		queryFn: getAuctions
	})

	const filtered = useMemo(() => {
		if (!data) return []
		return data.filter(item => {
			if (state) {
				if (item.state !== state) return false
			} else if (item.state === 'DRAFT') {
				return false
			}
			if (category && item.category !== category) return false
			if (type && item.type !== type) return false
			if (q.trim()) {
				const query = q.trim().toLowerCase()
				const matchTitle = item.title?.toLowerCase().includes(query)
				const matchDesc = item.description?.toLowerCase().includes(query)
				if (!(matchTitle || matchDesc)) return false
			}
			return true
		})
	}, [data, q, category, type, state])

	if (isPending || isError) {
		return <LoadingOrError error={error as Error | undefined} />
	}

	return (
		<>
			<Head title='AuctionHub — Auctions' />
			<div className='mx-auto max-w-6xl px-4 py-8 sm:px-6'>
				<div className='mb-6 grid gap-3 sm:grid-cols-4'>
					<input
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none dark:border-gray-700 dark:bg-gray-900'
						maxLength={100}
						onChange={e => setQ(e.target.value)}
						placeholder='Search auctions...'
						type='search'
						value={q}
					/>
					<select
						aria-label='Filter by category'
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-900'
						onChange={e => setCategory(e.target.value as AuctionCategory | '')}
						value={category}
					>
						<option value=''>All categories</option>
						{CATEGORIES.map(c => (
							<option key={c} value={c}>
								{c}
							</option>
						))}
					</select>
					<select
						aria-label='Filter by mechanism'
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-900'
						onChange={e => setType(e.target.value as AuctionType | '')}
						value={type}
					>
						<option value=''>All mechanisms</option>
						{TYPES.map(t => (
							<option key={t} value={t}>
								{t}
							</option>
						))}
					</select>
					<select
						aria-label='Filter by state'
						className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-900'
						onChange={e => setState(e.target.value as AuctionState | '')}
						value={state}
					>
						<option value=''>All public states</option>
						{STATES.map(s => (
							<option key={s} value={s}>
								{s}
							</option>
						))}
					</select>
				</div>

				{filtered.length === 0 ? (
					<div className='rounded-lg border border-gray-300 border-dashed py-16 text-center text-gray-500 text-sm dark:border-gray-700'>
						No auctions match your filters.
					</div>
				) : (
					<div className='grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3'>
						{filtered.map(auction => (
							<Auction auction={auction} key={auction.id} />
						))}
					</div>
				)}
			</div>
		</>
	)
}
