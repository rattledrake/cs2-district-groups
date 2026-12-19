import { LocalizedNumber, Unit } from "cs2/l10n"
import { Icon } from "cs2/ui"

import { kNoValue } from "../constants"
import { VanillaLocale } from "../utils/locale"

import { GameText } from "./GameText"
import { glyphIconSrc } from "./icons"
import { VC } from "./vanilla"

import css from "./ParkRating.module.scss"

interface ParkRatingProps {
    // Out of five stars, or kNoValue for a park without a rating
    rating: number
}

// A park's rating as the game's own row of five stars, or N/A for a park without one.
export const ParkRatingStars = ({ rating }: ParkRatingProps) =>
    rating === kNoValue ? (
        <GameText label={VanillaLocale.ratingNotAvailable} />
    ) : (
        <div className={css.stars}>
            <VC.StarRatingBar rating={rating} className={css.starBar} />
        </div>
    )

// A rating as a number beside a single star, or N/A when there is none to read out.
export const ParkRatingScore = ({ rating }: ParkRatingProps) =>
    rating === kNoValue ? (
        <GameText label={VanillaLocale.ratingNotAvailable} />
    ) : (
        <div className={css.score}>
            <LocalizedNumber value={rating} unit={Unit.FloatSingleFraction} />
            <Icon tinted={true} className={css.scoreStar} src={glyphIconSrc("RatingStar")} />
        </div>
    )
