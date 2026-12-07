import {keepPreviousData, useQuery} from '@tanstack/react-query'
import type {ChangeEvent, ReactNode} from 'react'
import {useCallback, useState} from 'react'
import {
	type AuctionCategory,
	type AuctionPage,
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
const PAGE_SIZE = 6

interface FilterBarProperties {
	q: string
	category: AuctionCategory | ''
	type: AuctionType | ''
	state: AuctionState | ''
	onSearchChange: (e: ChangeEvent<HTMLInputElement>) => void
	onCategoryChange: (e: ChangeEvent<HTMLSelectElement>) => void
	onTypeChange: (e: ChangeEvent<HTMLSelectElement>) => void
	onStateChange: (e: ChangeEvent<HTMLSelectElement>) => void
}

function FilterBar({
	q,
	category,
	type,
	state,
	onSearchChange,
	onCategoryChange,
	onTypeChange,
	onStateChange
}: FilterBarProperties) {
	return (
		<div className='mb-6 grid gap-3 sm:grid-cols-4'>
			<input
				className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none dark:border-gray-700 dark:bg-gray-900'
				maxLength={100}
				onChange={onSearchChange}
				placeholder='Search auctions...'
				type='search'
				value={q}
			/>
			<select
				aria-label='Filter by category'
				className='rounded-md border border-gray-300 bg-white px-3 py-2 text-sm dark:border-gray-700 dark:bg-gray-900'
				onChange={onCategoryChange}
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
				onChange={onTypeChange}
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
				onChange={onStateChange}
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
	)
}

interface PaginationBarProperties {
	pageNumber: number
	hasNext: boolean
	onPrevious: () => void
	onNext: () => void
}

function PaginationBar({
	pageNumber,
	hasNext,
	onPrevious,
	onNext
}: PaginationBarProperties) {
	return (
		<nav
			aria-label='Pagination'
			className='mt-8 flex items-center justify-between border-gray-200 border-t pt-4 dark:border-gray-800'
		>
			<button
				className='rounded-md border border-gray-300 px-3.5 py-1.5 font-medium text-gray-700 text-sm transition hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-40 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800'
				disabled={pageNumber <= 1}
				onClick={onPrevious}
				type='button'
			>
				Previous
			</button>
			<span className='text-gray-600 text-sm dark:text-gray-400'>
				Page {pageNumber}
			</span>
			<button
				className='rounded-md border border-gray-300 px-3.5 py-1.5 font-medium text-gray-700 text-sm transition hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-40 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800'
				disabled={!hasNext}
				onClick={onNext}
				type='button'
			>
				Next
			</button>
		</nav>
	)
}

interface ResultsOptions {
	isPending: boolean
	data: AuctionPage | undefined
	pageNumber: number
	onPrevious: () => void
	onNext: () => void
}

function renderResults({
	isPending,
	data,
	pageNumber,
	onPrevious,
	onNext
}: ResultsOptions): ReactNode {
	if (isPending && !data) {
		return <LoadingOrError />
	}
	if (!data || data.items.length === 0) {
		return (
			<div className='rounded-lg border border-gray-300 border-dashed py-16 text-center text-gray-500 text-sm dark:border-gray-700'>
				No auctions match your filters.
			</div>
		)
	}
	return (
		<>
			<div className='grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3'>
				{data.items.map(auction => (
					<Auction auction={auction} key={auction.id} />
				))}
			</div>
			<PaginationBar
				hasNext={Boolean(data.nextCursor)}
				onNext={onNext}
				onPrevious={onPrevious}
				pageNumber={pageNumber}
			/>
		</>
	)
}

function useGalleryState() {
	const [q, setQ] = useState('')
	const [category, setCategory] = useState<AuctionCategory | ''>('')
	const [type, setType] = useState<AuctionType | ''>('')
	const [state, setState] = useState<AuctionState | ''>('')
	const [cursorStack, setCursorStack] = useState<(string | null)[]>([null])

	const onSearchChange = useCallback((e: ChangeEvent<HTMLInputElement>) => {
		setQ(e.target.value)
		setCursorStack([null])
	}, [])
	const onCategoryChange = useCallback((e: ChangeEvent<HTMLSelectElement>) => {
		setCategory(e.target.value as AuctionCategory | '')
		setCursorStack([null])
	}, [])
	const onTypeChange = useCallback((e: ChangeEvent<HTMLSelectElement>) => {
		setType(e.target.value as AuctionType | '')
		setCursorStack([null])
	}, [])
	const onStateChange = useCallback((e: ChangeEvent<HTMLSelectElement>) => {
		setState(e.target.value as AuctionState | '')
		setCursorStack([null])
	}, [])
	const onPrevious = useCallback(() => {
		globalThis.scrollTo(0, 0)
		setCursorStack(prev => prev.slice(0, -1))
	}, [])

	return {
		category,
		cursorStack,
		onCategoryChange,
		onPrevious,
		onSearchChange,
		onStateChange,
		onTypeChange,
		q,
		setCursorStack,
		state,
		type
	}
}

export function Gallery() {
	const g = useGalleryState()
	const currentCursor = g.cursorStack.at(-1) ?? null
	const {isPending, isError, error, data} = useQuery({
		queryKey: [
			'auctions',
			{
				q: g.q,
				category: g.category,
				type: g.type,
				state: g.state,
				cursor: currentCursor,
				limit: PAGE_SIZE
			}
		],
		queryFn: () =>
			getAuctions({
				q: g.q,
				category: g.category,
				type: g.type,
				state: g.state,
				cursor: currentCursor,
				limit: PAGE_SIZE
			}),
		placeholderData: keepPreviousData
	})
	const onNext = useCallback(() => {
		if (!data?.nextCursor) return
		globalThis.scrollTo(0, 0)
		g.setCursorStack(prev => [...prev, data.nextCursor])
	}, [data?.nextCursor, g.setCursorStack])

	if (isError) return <LoadingOrError error={error as Error} />

	return (
		<>
			<Head title='AuctionHub — Auctions' />
			<div className='mx-auto max-w-6xl px-4 py-8 sm:px-6'>
				<FilterBar
					category={g.category}
					onCategoryChange={g.onCategoryChange}
					onSearchChange={g.onSearchChange}
					onStateChange={g.onStateChange}
					onTypeChange={g.onTypeChange}
					q={g.q}
					state={g.state}
					type={g.type}
				/>
				{renderResults({
					isPending,
					data,
					pageNumber: g.cursorStack.length,
					onPrevious: g.onPrevious,
					onNext
				})}
			</div>
		</>
	)
}
