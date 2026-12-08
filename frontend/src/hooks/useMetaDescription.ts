import { useEffect } from 'react'

const DEFAULT_DESCRIPTION =
  'FinnShop: browse the latest products across every category and check out in a few steps.'

function descriptionTag() {
  let tag = document.querySelector<HTMLMetaElement>('meta[name="description"]')
  if (!tag) {
    tag = document.createElement('meta')
    tag.name = 'description'
    document.head.appendChild(tag)
  }
  return tag
}

/** Sets the page's meta description and restores the default when the page unmounts. */
export function useMetaDescription(description: string) {
  useEffect(() => {
    const tag = descriptionTag()
    tag.content = description.trim().slice(0, 160) || DEFAULT_DESCRIPTION
    return () => {
      tag.content = DEFAULT_DESCRIPTION
    }
  }, [description])
}
